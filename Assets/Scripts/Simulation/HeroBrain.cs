using System;
using System.Collections.Generic;
using System.Linq;

// Decides for all heroes: which card, which target, which answer. It looks one card ahead and
// knows the hands of all heroes, as players who talk to each other do.
public sealed class HeroBrain
{
    private const float ActionValue = 4.5f;
    private const float Forced = 100f;
    private static readonly DamageType[] AttackTypes = { DamageType.Melee, DamageType.Ranged, DamageType.Magic };

    private readonly GameSession _game;
    private readonly SimulatedTable _table;
    private readonly HeroTactic _tactic;
    private readonly IRandom _random;
    private readonly State _state;

    // What the last card promises to the next one.
    private List<NextCardCardEffect> _promises = new List<NextCardCardEffect>();
    private CardData _lastAttackCard;

    private BossController Boss => _game.Boss;

    private sealed class State : IBossState
    {
        public GameSession Game;
        public IRandom Rolls;
        public BossController Boss => Game.Boss;
        public HeroTracker Heroes => Game.Heroes;
        public Player ActiveHero { get; set; }
        public int Round => Game.Round;
        public IRandom Random => Rolls;

        // What the earlier effects of the ability in question will have changed.
        public readonly Dictionary<string, decimal> Expected = new Dictionary<string, decimal>();
        public decimal GetVariable(string variable) =>
            Expected.TryGetValue(variable ?? string.Empty, out decimal value) ? value : Boss.GetVariable(variable);
    }

    public HeroBrain(GameSession game, SimulatedTable table, HeroTactic tactic, IRandom random)
    {
        _game = game;
        _table = table;
        _tactic = tactic;
        _random = random;
        _state = new State { Game = game, Rolls = random };
    }

    // Some bosses heal by what is left of their shields or parts at the end of the round. Then every
    // point the heroes take away there is as good as damage.
    private bool HealsBy(BossEffectValue.Mode source) => GetHealingPer(source) > 0;

    // How much the boss heals at the end of a round for each of these things.
    private float GetHealingPer(BossEffectValue.Mode source)
    {
        foreach (BossTrigger trigger in Boss.Data.modularTriggers)
            if (trigger is BossRoundTrigger)
                foreach (BossEffect effect in trigger.effects)
                    if (effect is BossHealEffect heal)
                    {
                        bool isFirst = heal.amount.mode == source;
                        bool hasSecond = heal.amount.operation != BossOperation.None;
                        if (!isFirst && !(hasSecond && heal.amount.second.mode == source))
                            continue;
                        BossValueSource other = isFirst ? heal.amount.second : heal.amount.First;
                        return heal.amount.operation == BossOperation.Times && other.mode == BossEffectValue.Mode.Constant ? other.constant : 1;
                    }
        return 0;
    }

    public void Remember(CardData card)
    {
        if (!card.isItem)
            _promises = card.effects.OfType<NextCardCardEffect>().ToList();
        if (card.Contains(CardKind.Attack))
            _lastAttackCard = card;
    }

    // The worth of a card without knowing the situation

    public float GetWorth(CardData card) => GetWorth(card, _tactic);

    public static float GetWorth(CardData card, HeroTactic tactic)
    {
        float worth = 0;
        foreach (CardEffect effect in card.effects)
            worth += effect switch
            {
                AttackCardEffect { damageType: DamageType.Poison } poison => 3f * Average(poison.damage, 3, 4) * tactic.Attack,
                AttackCardEffect attack => Average(attack.damage, 3, 4) * tactic.Attack,
                SupportCardEffect support => Average(support.damage, 3, 4) * 0.8f * tactic.Attack,
                ProtectionCardEffect protection => Average(protection.protection, 3, 4) * tactic.Protection,
                HealCardEffect heal => Average(heal.healing, 3, 4) * 0.7f * tactic.Healing * (heal.targetMode == TargetMode.AllPlayers ? 2 : heal.targetMode == TargetMode.TwoPlayers ? 1.7f : 1),
                LightningCardEffect lightning => lightning.additionalActions * 3.6f,
                ExtraTurnCardEffect => 2.5f,
                PlayFromPileCardEffect pile => pile.cards * 3f,
                DrawCardEffect draw => Average(draw.cardsToDraw, 3, 4) * (draw.targetMode == TargetMode.AllPlayers ? 1.8f : 0.8f),
                AttackBoostCardEffect or NextCardCardEffect or RepeatLastAttackCardEffect => 3f,
                WeakenNextAttacksCardEffect weaken => weaken.amount * 2.5f * tactic.Protection,
                WardCardEffect or PreventAbilityCardEffect => 3f * tactic.Protection + 1,
                ShieldStrikeCardEffect strike => Average(strike.damage, 3, 4) * 0.7f,
                PoisonBurstCardEffect or PoisonBoostCardEffect => 3f,
                RemoveStatusCardEffect or RemoveCurseCardEffect => 1.2f,
                _ => 0f
            };
        return worth;
    }

    private static float Average(EffectValue value, int round, int bossAttack) => value.mode switch
    {
        EffectValue.Mode.CurrentRound => round,
        EffectValue.Mode.RandomRange => (value.min + value.max) / 2f,
        EffectValue.Mode.BossAttackAgainstPlayer => bossAttack,
        _ => value.constant
    };

    // Slime is never discarded or given away.
    public CardData FindWorst(SimulatedSeat seat, CardData except = null) =>
        seat.Hand.Where(card => !_table.Cards.IsSlime(card) && card != except).Lowest(GetWorth);

    // Phase 6: everything over the limit, and cards that are weaker than what the pile offers.
    public List<CardData> ChooseDiscards(SimulatedSeat seat)
    {
        float Keep(CardData card)
        {
            float worth = GetWorth(card);
            SupportCardEffect support = card.effects.OfType<SupportCardEffect>().FirstOrDefault();
            return support != null && !seat.Hand.Any(other => other.Contains(CardKind.Attack, support.damageType)) ? worth * 0.8f : worth;
        }

        List<CardData> sorted = seat.Hand.Where(card => !_table.Cards.IsSlime(card)).OrderBy(Keep).ToList();
        int over = seat.Hand.Count - seat.HandLimit;
        return sorted.Where((card, index) => index < over || Keep(card) < seat.KeepValue).ToList();
    }

    // Choosing cards

    public Player ChooseStartPlayer()
    {
        Look();
        return _table.Seats.Highest(seat => seat.Hand.Count == 0 ? -1 : seat.Hand.Max(card => Score(seat, card))).Player;
    }

    public CardData ChooseBest(SimulatedSeat seat, IEnumerable<CardData> cards, out float score)
    {
        Look();
        CardData best = null;
        score = float.MinValue;
        foreach (CardData card in cards)
        {
            float value = Score(seat, card);
            if (value > score)
                (best, score) = (card, value);
        }
        return best;
    }

    // The average result of a random hand card.
    public float ScoreRandom(SimulatedSeat seat)
    {
        Look();
        return seat.Hand.Average(card => Score(seat, card));
    }

    private readonly float[] _attackPower = new float[3];
    private readonly float[] _supportPower = new float[3];
    private float _shieldPoint;
    private float _partPoint;
    private float _markedShield;
    private float _wholePart;

    // What the heroes could still do this round, per type of damage.
    private void Look()
    {
        Array.Clear(_attackPower, 0, _attackPower.Length);
        Array.Clear(_supportPower, 0, _supportPower.Length);
        bool isHurt = Boss.CurrentHP < Boss.MaxHP;
        _shieldPoint = isHurt && HealsBy(BossEffectValue.Mode.RemainingShields) ? 0.95f : 0;
        _partPoint = isHurt && HealsBy(BossEffectValue.Mode.PartHealth) ? 1f : 0.8f;
        _markedShield = isHurt ? GetHealingPer(BossEffectValue.Mode.MarkedShields) : 0;
        _wholePart = isHurt ? GetHealingPer(BossEffectValue.Mode.PresentParts) : 0;
        foreach (SimulatedSeat seat in _table.Seats)
        {
            int actions = seat.Player.ActionsRemaining;
            if (actions == 0)
                continue;
            float share = Math.Min(1f, (actions + 0.5f) / Math.Max(1, seat.Hand.Count));
            int threat = Boss.GetPlannedAttack(seat.Player)?.Damage ?? 0;
            foreach (CardData card in seat.Hand)
                foreach (CardEffect effect in card.effects)
                {
                    if (effect is AttackCardEffect attack && attack.damageType.IsAttack())
                        _attackPower[(int)attack.damageType] += share * Average(attack.damage, _game.Round, threat);
                    else if (effect is SupportCardEffect support)
                        _supportPower[(int)support.damageType] += share * Average(support.damage, _game.Round, threat);
                }
        }
    }

    // Rounds the fight will probably still last.
    private float RoundsLeft
    {
        get
        {
            float perRound = _game.Round > 1 ? Math.Max(5f, (Boss.MaxHP - Boss.CurrentHP) / (float)(_game.Round - 1)) : Boss.MaxHP / 5f;
            return Math.Clamp(Boss.CurrentHP / Math.Max(1f, perRound), 1f, 6f);
        }
    }

    private int Threat(Player player) => Boss.GetPlannedAttack(player)?.Damage ?? 0;
    private int SureLoss(Player player) => Threat(player) + player.GetTokens(StatusEffectType.Poison);

    // Health is worth more the closer a hero is to defeat.
    private float Urgency(Player player)
    {
        float left = player.Health - SureLoss(player) - 3;
        return 0.5f + Math.Clamp((16 - left) / 16f, 0, 1) * 1.2f;
    }

    private float TokenCost(Player player, StatusEffectType type) => type switch
    {
        StatusEffectType.Poison => RoundsLeft * _tactic.Healing * Urgency(player),
        StatusEffectType.Fire => 0.9f * RoundsLeft,
        StatusEffectType.Panic => 1.8f,
        StatusEffectType.Paralysis => 0.5f + 0.5f * RoundsLeft,
        StatusEffectType.Curse or StatusEffectType.Slime => 2.5f,
        _ => 0f
    };

    private float LossCost(Player player, float amount)
    {
        if (amount <= 0)
            return 0;
        // A defeat now is worse than anything else.
        return amount >= player.Health ? 60 : amount * Math.Max(0.3f, _tactic.Healing) * Urgency(player);
    }

    private float GainOfHealth(Player player, float amount)
    {
        float gain = Math.Min(amount, player.MaxHealth - player.Health);
        if (gain <= 0)
            return 0;
        int left = player.Health - SureLoss(player);
        if (left <= 0)
            return left + gain > 0 ? 40 : gain * 3;
        return gain * _tactic.Healing * Urgency(player);
    }

    private float GainOfProtection(Player player, float amount, int threat)
    {
        float blocked = Math.Min(amount, threat);
        if (blocked <= 0)
            return 0;

        PlannedBossAttack attack = Boss.GetPlannedAttack(player);
        float value = blocked * _tactic.Protection * Urgency(player) - 0.1f * (amount - blocked);
        if (blocked >= threat)
            value += attack.StatusTokens * TokenCost(player, attack.StatusEffect) * Math.Min(1, _tactic.Protection);
        int left = player.Health - threat - player.GetTokens(StatusEffectType.Poison);
        if (left <= 0)
            value += left + blocked > 0 ? 40 : blocked * 3;
        if (_tactic.ProtectsFirst)
            value += Forced;
        return value;
    }

    // The worth of a hit, including what the boss does in return.
    private float ScoreDamage(SimulatedSeat seat, float amount, DamageType type, bool isSupport, bool ignoresShield, float powerInHand)
    {
        if (amount <= 0 || Boss.IsImmuneTo(type))
            return 0;
        if (type == DamageType.Poison)
            return amount * (RoundsLeft - 0.3f) * _tactic.Attack;

        float value = 0;
        float left = amount;
        if (type.TryGetShield(out ShieldType shieldType))
        {
            int shield = Boss.GetShield(shieldType);
            float absorbed = Math.Min(shield, amount);
            left -= absorbed;
            // A shield is only worth breaking if enough damage follows.
            float total = Math.Max(amount, powerInHand);
            value += absorbed * Math.Max(_shieldPoint, Math.Max(0.1f, (total - shield) / total) * 0.9f);
            if (shield > 0 && left >= 0 && amount >= shield)
            {
                if (seat.Player.Has(HeroType.Halfing))
                    value += HeroAbilities.HalflingShieldDamage;
                ShieldMark mark = Boss.GetShieldMark(shieldType);
                if (mark != ShieldMark.None)
                    value += _markedShield;
                if (mark != ShieldMark.None && !ignoresShield)
                    value -= Cost(seat, trigger => trigger is BossMarkedShieldTrigger marked && marked.mark == mark);
            }
        }

        if (left > 0)
        {
            float toBoss = left;
            BossPart part = type.IsAttack() ? FindPart(type, isSupport ? DamageSource.Support : DamageSource.Attack) : null;
            if (part != null)
            {
                float taken = Math.Min(part.Health, part.IsWeakTo(type, isSupport ? DamageSource.Support : DamageSource.Attack) ? left : Math.Min(left, part.Data.otherDamage));
                if (part.Data.rule != BossPartRule.Shares)
                    toBoss = Math.Min(toBoss, part.Data.damageToBoss);
                value += taken * (part.Data.rule == BossPartRule.Shares ? 0.4f : _partPoint);
                bool isDefeated = taken >= part.Health;
                if (isDefeated)
                    value += _wholePart * Math.Min(RoundsLeft, 2);
                value -= 0.7f * Cost(seat, trigger => trigger is BossPartTrigger hit && (string.IsNullOrEmpty(hit.part) || hit.part == part.Name)
                    && (hit.moment == BossPartMoment.Hit || isDefeated));
            }
            if (toBoss >= Boss.CurrentHP)
                value += 500;
            value += Math.Min(toBoss, Boss.CurrentHP);
        }

        value *= _tactic.Attack;
        value -= Cost(seat, trigger => trigger is BossHitReactionTrigger hit && amount >= hit.hitThreshold && (hit.damageType == DamageType.None || hit.damageType == type));
        return value;
    }

    private BossPart FindPart(DamageType type, DamageSource source)
    {
        foreach (BossPart part in Boss.Parts)
            if (Boss.IsPresent(part) && part.Data.rule != BossPartRule.Guards && part.IsWeakTo(type, source))
                return part;
        return Boss.Guard;
    }

    // What the abilities of the boss that would answer now cost the heroes.
    private float Cost(SimulatedSeat seat, Func<BossTrigger, bool> fires)
    {
        float cost = 0;
        _state.ActiveHero = seat.Player;
        foreach (BossTrigger trigger in Boss.Data.modularTriggers)
        {
            if (!fires(trigger) || !_game.MayFire(trigger, seat.Player) || !trigger.AreConditionsMet(_state))
                continue;
            foreach (BossEffect effect in trigger.effects)
            {
                cost += Cost(seat, effect);
                if (effect is BossVariableEffect change && !string.IsNullOrEmpty(change.variable))
                    _state.Expected[change.variable] = change.GetResult(_state, BossNumber.From(Average(change.amount)));
            }
            _state.Expected.Clear();
        }
        return cost;
    }

    private float Cost(SimulatedSeat seat, BossEffect effect)
    {
        float Each(BossTargetMode mode, Func<Player, float> cost) => mode switch
        {
            BossTargetMode.ActivePlayer => cost(seat.Player),
            BossTargetMode.AllPlayers => _table.Seats.Sum(other => cost(other.Player)),
            BossTargetMode.MarkedPlayer => Boss.MarkedHero != null ? cost(Boss.MarkedHero) : 0,
            _ => cost(seat.Player)
        };

        switch (effect)
        {
            case BossDamagePlayersEffect damage:
                float amount = Average(damage.damage);
                return Each(damage.targetMode, player => LossCost(player, amount * CountPer(damage.per, player)));
            case BossStatusPlayersEffect status:
                return Average(status.tokens) * Each(status.targetMode, player => TokenCost(player, status.statusEffect));
            case BossHealEffect heal:
                return Math.Min(Average(heal.amount), Boss.MaxHP - Boss.CurrentHP) * _tactic.Attack;
            case BossAttackUpEffect up:
                return Average(up.amount) * Math.Max(0.3f, _tactic.Protection) * (up.targetMode == BossTargetMode.ActivePlayer ? 1 : _table.Seats.Count);
            case BossThreatenEffect or BossMarkHeroEffect:
                return 3;
            case BossVariableEffect change:
                return GetCostOfChange(seat, change);
            // What the heroes want to happen.
            case BossLoseHealthEffect loss:
                float lost = Average(loss.amount);
                return lost >= Boss.CurrentHP ? -500 : -lost * _tactic.Attack;
            case BossPoisonEffect poison:
                return -Average(poison.tokens) * (RoundsLeft - 0.3f) * _tactic.Attack;
            case BossAttackDownEffect down:
                return -Average(down.amount) * Math.Max(0.3f, _tactic.Protection) * _table.Seats.Count * (down.duration == BossDuration.Lasting ? Math.Min(RoundsLeft, 3) * 0.6f : 1);
            case BossCardsEffect { action: BossCardAction.DrawCards } cards:
                return -Average(cards.cards) * Each(cards.targetMode, player => NeedForCards(_table[player]));
            case BossCardsEffect { action: BossCardAction.DiscardFromHand or BossCardAction.LoseFromHand } cards:
                return Each(cards.targetMode, player => CostOfHandCards(_table[player], (int)Average(cards.cards)));
            case BossCardsEffect or BossWeakenHeroesEffect:
                return 1.2f;
            default:
                return 0;
        }
    }

    private static int CountPer(BossDamagePer per, Player player) => per switch
    {
        BossDamagePer.PoisonToken => player.GetTokens(StatusEffectType.Poison),
        BossDamagePer.PanicToken => player.GetTokens(StatusEffectType.Panic),
        BossDamagePer.ParalysisToken => player.GetTokens(StatusEffectType.Paralysis),
        BossDamagePer.FireToken => player.GetTokens(StatusEffectType.Fire),
        BossDamagePer.Curse => player.HiddenCurses + player.Curses.Count,
        _ => 1
    };

    // At the end of a round the hand is filled up again, so only good cards are a loss.
    private float CostOfHandCards(SimulatedSeat seat, int count) =>
        seat.Hand.Where(card => !_table.Cards.IsSlime(card)).Select(GetWorth).OrderBy(worth => worth).Take(count).Sum() * 0.4f;

    // A variable can be the damage of an ability, or set one off when it gets high or low enough.
    private float GetCostOfChange(SimulatedSeat seat, BossVariableEffect change)
    {
        if (string.IsNullOrEmpty(change.variable) || _isFollowing)
            return 0;
        decimal now = _state.GetVariable(change.variable);
        float difference = (float)(change.GetResult(_state, BossNumber.From(Average(change.amount))) - now);
        if (difference == 0)
            return 0;

        float cost = IsDamage(change.variable) ? difference * RoundsLeft * _table.Seats.Count * Math.Max(0.4f, _tactic.Healing) : 0;
        foreach (BossTrigger trigger in Boss.Data.modularTriggers)
        {
            if (!(trigger is BossVariableTrigger reaction) || reaction.variable != change.variable || reaction.direction == BossVariableDirection.Changes)
                continue;
            float direction = reaction.direction == BossVariableDirection.Rises ? 1 : -1;
            float distance = (reaction.reaches - (float)now) * direction;
            if (distance <= 0)
                continue;
            _isFollowing = true;
            float outcome = trigger.effects.Sum(effect => Cost(seat, effect));
            _isFollowing = false;
            // The closer it is, the more every step counts.
            cost += outcome * Math.Clamp(difference * direction / distance, -1, 1);
        }
        return cost;
    }

    private bool _isFollowing;

    private bool IsDamage(string variable)
    {
        foreach (BossTrigger trigger in Boss.Data.modularTriggers)
            foreach (BossEffect effect in trigger.effects)
                if (effect is BossDamagePlayersEffect damage && damage.damage.Uses(BossEffectValue.Mode.Variable, variable))
                    return true;
        return false;
    }

    // What the boss does in return for the card itself, whatever it hits.
    private float CostOfPlaying(SimulatedSeat seat, CardData card) => Cost(seat, trigger => trigger is BossCardPlayedTrigger reaction
        && reaction.kind.Fits(card, reaction.damageType) && CountFits(reaction, seat.Player));

    // The same for an unknown card from the pile.
    private float CostOfUnknownCard(SimulatedSeat seat)
    {
        if (!Boss.Data.modularTriggers.Exists(trigger => trigger is BossCardPlayedTrigger))
            return 0;
        float cost = 0;
        foreach (CardData card in seat.Deck)
            cost += CostOfPlaying(seat, card);
        return cost / seat.Deck.Length;
    }

    private float Average(BossEffectValue value)
    {
        if (!value.IsRandom)
            return value.Evaluate(_state);
        // The middle of every random source, without using up a random number of the fight.
        float result = (float)value.Combine(Middle(value.First), value.operation == BossOperation.None ? 0 : Middle(value.second)) + value.bonus;
        return result + value.perDifficulty * (Boss.Difficulty - Difficulty.Advanced);
    }

    private decimal Middle(BossValueSource source) =>
        source.mode == BossEffectValue.Mode.RandomRange ? (source.min + source.max) / 2m : source.Get(_state);

    // How good it is to play this card right now.
    public float Score(SimulatedSeat seat, CardData card)
    {
        Player player = seat.Player;
        float score = 0;
        int threat = Threat(player);
        Span<bool> played = stackalloc bool[3];
        for (int i = 0; i < 3; i++)
            played[i] = _game.WasAttackTypePlayedThisRound(AttackTypes[i]);
        int[] threats = null;
        float attackDamage = 0;
        float boost = player.PendingAttackBoost;
        bool hasProtected = player.HasProtectedThisRound;
        bool hasOtherCards = seat.Hand.Count > 1;
        bool isStopped = false;

        if (!card.isItem)
            foreach (NextCardCardEffect promise in _promises)
                if (card.Contains(promise.kind, promise.damageType))
                    score += 2.5f;

        foreach (CardEffect effect in card.effects)
        {
            if (isStopped)
                break;
            switch (effect)
            {
                case AttackCardEffect attack:
                {
                    bool isAttack = attack.damageType.IsAttack();
                    float amount = Average(attack.damage, _game.Round, threat) + boost;
                    boost = 0;
                    if (isAttack)
                        amount = Math.Max(0, amount - player.AttackPenalty);
                    float power = 0;
                    if (isAttack)
                    {
                        int type = (int)attack.damageType;
                        power = _attackPower[type] + _supportPower[type];
                        if (!played[type])
                        {
                            float shield = Boss.GetShield((ShieldType)attack.damageType);
                            score += 0.5f * _supportPower[type] * Math.Max(0.1f, (power - shield) / Math.Max(1, power)) * _tactic.Attack;
                        }
                        played[type] = true;
                        attackDamage += amount;
                        // The troll plays another card after the first wound.
                        if (player.Has(HeroType.Troll) && amount > Boss.GetShield((ShieldType)attack.damageType))
                            score += 2;
                    }
                    score += ScoreDamage(seat, amount, attack.damageType, false,
                        attack.ignoresShieldEffect || HeroAbilities.IgnoresShieldEffect(player), power);
                    break;
                }
                case SupportCardEffect support:
                {
                    int type = (int)support.damageType;
                    if (!played[type] && !HeroAbilities.CanSupportWithoutAttack(player))
                        break;
                    float amount = Math.Max(0, Average(support.damage, _game.Round, threat) + HeroAbilities.GetSupportBonus(player, support.damageType) - player.AttackPenalty);
                    score += ScoreDamage(seat, amount, support.damageType, true, false, _attackPower[type] + _supportPower[type]);
                    break;
                }
                case ProtectionCardEffect protection:
                {
                    threats ??= _table.Seats.Select(other => Threat(other.Player)).ToArray();
                    float amount = Average(protection.protection, _game.Round, threat);
                    int best = 0;
                    float bestValue = 0;
                    for (int i = 0; i < threats.Length; i++)
                    {
                        float value = GainOfProtection(_table.Seats[i].Player, amount, threats[i]);
                        if (value > bestValue)
                            (best, bestValue) = (i, value);
                    }
                    score += bestValue;
                    if (bestValue > 0 && player.Has(HeroType.Dwarf) && amount >= threats[best] && seat.Hand.Any(other => other != card && other.Contains(CardKind.Attack)))
                        score += ActionValue;
                    threats[best] = Math.Max(0, threats[best] - (int)amount);
                    if (!hasProtected && player.Has(ClassType.Druid))
                        score += ActionValue;
                    hasProtected = true;
                    break;
                }
                case HealCardEffect heal:
                {
                    float amount = Average(heal.healing, _game.Round, threat);
                    if (amount < 0)
                        score -= LossCost(player, -amount);
                    else if (heal.targetMode == TargetMode.ActivePlayer)
                        score += GainOfHealth(player, amount);
                    else if (heal.targetMode == TargetMode.OnePlayer)
                        score += _table.Seats.Max(other => GainOfHealth(other.Player, amount));
                    else
                        score += _table.Seats.Select(other => GainOfHealth(other.Player, amount)).OrderByDescending(gain => gain)
                            .Take(heal.targetMode == TargetMode.TwoPlayers ? 2 : 9).Sum();
                    break;
                }
                case LightningCardEffect lightning:
                    score += lightning.additionalActions * (hasOtherCards ? ActionValue : 1.5f);
                    break;
                case ExtraTurnCardEffect:
                    score += ActionValue;
                    break;
                case PlayFromPileCardEffect pile:
                    score += pile.cards * ((pile.ignoresLightning ? 2.4f : ActionValue + 0.4f) - CostOfUnknownCard(seat));
                    break;
                case DrawCardEffect draw:
                    score += ScoreDraw(seat, draw);
                    break;
                case CleanseAttackCardEffect:
                    score += _table.Seats.Max(other => GainOfCleansing(other.Player));
                    break;
                case RedirectAttackCardEffect:
                    score += ScoreRedirect(player, out _);
                    break;
                case RemoveStatusCardEffect remove:
                {
                    int amount = (int)Average(remove.tokensToRemove, _game.Round, threat);
                    score += remove.targetMode switch
                    {
                        TargetMode.ActivePlayer => GainOfRemoving(player, amount),
                        TargetMode.AllPlayers => _table.Seats.Sum(other => GainOfRemoving(other.Player, amount)),
                        _ => _table.Seats.Max(other => GainOfRemoving(other.Player, amount))
                    };
                    break;
                }
                case RemoveCurseCardEffect:
                    score += _table.Seats.Any(other => other.Player.Curses.Count > 0) ? 3 : 0;
                    break;
                case AttackBoostCardEffect attackBoost:
                    score += seat.Hand.Any(other => other.Contains(CardKind.Attack)) ? Average(attackBoost.boost, _game.Round, threat) * _tactic.Attack : 0;
                    break;
                case NextCardCardEffect next:
                    score += (next.bonus > 0 ? next.bonus : 3) * (seat.Hand.Any(other => other != card && other.Contains(next.kind, next.damageType)) ? 1 : 0.2f);
                    break;
                case WeakenNextAttacksCardEffect weaken:
                    score += RoundsLeft > 1.2f ? weaken.amount * _table.Seats.Count * _tactic.Protection * 0.8f : 0;
                    break;
                case ShieldStrikeCardEffect strike:
                    score += AttackTypes.Max(type => ScoreStrike(seat, strike, (ShieldType)type));
                    break;
                case PoisonBurstCardEffect burst:
                {
                    float damage = Boss.PoisonDamage * burst.times;
                    score += damage >= Boss.CurrentHP ? 500 : (damage - (burst.removesTokens ? Boss.PoisonDamage * RoundsLeft : 0)) * _tactic.Attack;
                    break;
                }
                case PoisonBoostCardEffect:
                    score += Boss.PoisonTokens * RoundsLeft * _tactic.Attack;
                    break;
                case WardCardEffect ward:
                    score += (ward.ward == Ward.HealthLoss ? 5 : 3.5f) * Math.Max(0.4f, _tactic.Protection);
                    break;
                case PreventAbilityCardEffect:
                    score += (1.5f + 1.5f * _table.Seats.Count) * Math.Max(0.4f, _tactic.Protection);
                    break;
                case RepeatLastAttackCardEffect when _lastAttackCard != null:
                    score += Score(seat, _lastAttackCard);
                    break;
                case TakeTokenCardEffect:
                    score -= 1.8f;
                    break;
                case ConditionCardEffect condition:
                    isStopped = (condition.condition == CardCondition.AttackDamage ? attackDamage : player.Health) < condition.minimum;
                    break;
            }
        }

        if (_table.Cards.IsSlime(card))
            score += 2.5f + 1.2f * Math.Min(2, seat.Lost.Count);

        score -= CostOfPlaying(seat, card);
        if (!card.isItem)
            foreach (CurseCardData curse in player.Curses)
                if (curse.rule == CurseRule.ForEachHandCard && card.Contains(curse.handCards))
                    score -= curse.token == StatusEffectType.None ? LossCost(player, curse.amount) : curse.amount * TokenCost(player, curse.token);

        // Healing potions and the like are few, so they wait until they are needed.
        if (card.isItem && card.usesPerHero > 0)
            score -= 5 * _tactic.Healing;
        return score;
    }

    private static bool CountFits(BossCardPlayedTrigger reaction, Player player)
    {
        int count = 1;
        foreach (CardData card in player.PlayedCards)
            if (reaction.kind.Fits(card, reaction.damageType))
                count++;
        return count >= reaction.fromCount && (reaction.toCount == 0 || count <= reaction.toCount);
    }

    private float ScoreDraw(SimulatedSeat seat, DrawCardEffect draw)
    {
        float count = Average(draw.cardsToDraw, _game.Round, 0);
        if (count < 0)
            return draw.targetMode == TargetMode.ActivePlayer ? count * 1.2f : count * 0.3f;
        return draw.targetMode switch
        {
            TargetMode.AllPlayers => _table.Seats.Sum(other => count * NeedForCards(other)),
            TargetMode.ActivePlayer => count * NeedForCards(seat),
            _ => count * _table.Seats.Max(NeedForCards)
        };
    }

    // Cards are worth most to a hero who has more actions than cards.
    private static float NeedForCards(SimulatedSeat seat) =>
        seat.Hand.Count <= seat.Player.ActionsRemaining ? 1.5f : seat.Player.ActionsRemaining > 0 ? 0.6f : 0.4f;

    public SimulatedSeat ChooseWhoDraws(int count) => _table.Seats.Highest(NeedForCards);

    private float GainOfCleansing(Player player)
    {
        PlannedBossAttack attack = Boss.GetPlannedAttack(player);
        return attack == null || attack.Damage <= 0 ? 0 : attack.StatusTokens * TokenCost(player, attack.StatusEffect) * _tactic.Protection;
    }

    private float GainOfRemoving(Player player, int amount)
    {
        float gain = 0;
        Span<int> left = stackalloc int[Player.TokenTypes.Count];
        for (int i = 0; i < left.Length; i++)
            left[i] = player.GetTokens(Player.TokenTypes[i]);
        for (; amount > 0; amount--)
        {
            int best = -1;
            for (int i = 0; i < left.Length; i++)
                if (left[i] > 0 && (best < 0 || TokenCost(player, Player.TokenTypes[i]) > TokenCost(player, Player.TokenTypes[best])))
                    best = i;
            if (best < 0)
                break;
            left[best]--;
            gain += TokenCost(player, Player.TokenTypes[best]);
        }
        return gain;
    }

    private float ScoreRedirect(Player player, out Player from)
    {
        from = null;
        float best = 0;
        float Danger(Player hero, int damage) => damage <= 0 ? 0 : hero.Health <= damage + hero.GetTokens(StatusEffectType.Poison) ? 60 : damage * _tactic.Protection * Urgency(hero);
        foreach (SimulatedSeat seat in _table.Seats)
        {
            int threat = Threat(seat.Player);
            if (seat.Player == player || threat <= 0)
                continue;
            float gain = Danger(player, Threat(player)) + Danger(seat.Player, threat) - Danger(player, threat);
            if (from == null || gain > best)
                (from, best) = (seat.Player, gain);
        }
        return best;
    }

    private float ScoreStrike(SimulatedSeat seat, ShieldStrikeCardEffect strike, ShieldType type)
    {
        int shield = Boss.GetShield(type);
        if (shield == 0)
            return 0;
        int amount = strike.damage.constant;
        float power = _attackPower[(int)type] + _supportPower[(int)type];
        float value = Math.Min(shield, amount) * Math.Max(_shieldPoint, Math.Clamp(power / Math.Max(1f, shield), 0.1f, 1f)) * _tactic.Attack;
        if (amount < shield)
            return value;
        ShieldMark mark = Boss.GetShieldMark(type);
        if (mark != ShieldMark.None && !strike.suppressShieldTrigger)
            value -= Cost(seat, trigger => trigger is BossMarkedShieldTrigger marked && marked.mark == mark);
        return value + strike.poisonOnBreak.constant * RoundsLeft * _tactic.Attack
            + (seat.Player.Has(HeroType.Halfing) ? HeroAbilities.HalflingShieldDamage : 0);
    }

    // Answers. For an unknown question, chance decides.

    public Player ChooseAnyone() => _table.Seats[_random.Range(0, _table.Seats.Count)].Player;

    public Player ChooseTarget(Question question) => FindTarget(question) ?? ChooseAnyone();

    private Player FindTarget(Question question)
    {
        Look();
        Player active = _game.CurrentPlayer;
        int amount = question.Amount;
        Player Best(Func<Player, float> value, Func<Player, bool> fits = null) =>
            _table.Seats.Select(seat => seat.Player).Where(player => fits == null || fits(player)).Highest(value);

        switch (question.Kind)
        {
            case QuestionKind.Protect:
                return Best(player => GainOfProtection(player, amount, Threat(player)));
            case QuestionKind.Heal:
            case QuestionKind.HealAnother:
                // The second target of a card must be another hero.
                Player taken = question.Kind == QuestionKind.HealAnother ? _firstHealed : null;
                _firstHealed = Best(player => GainOfHealth(player, amount) + 0.01f * (player.MaxHealth - player.Health), player => player != taken);
                return _firstHealed;
            case QuestionKind.RemoveTokens:
                return Best(player => GainOfRemoving(player, amount));
            case QuestionKind.ExtraTurn:
                CardData card = question.Card;
                // "This hero" is the one who just drew cards.
                if (card.effects.Exists(effect => effect is ExtraTurnCardEffect turn && turn.targetMode == TargetMode.PreviousTarget) && _table.LastDrawTarget != null)
                    return _table.LastDrawTarget;
                bool isForOthers = card.description.Contains("anderer Held");
                return Best(player => _table[player].Hand.Count == 0 ? -100 : _table[player].Hand.Max(other => Score(_table[player], other)),
                    player => !isForOthers || player != active);
            case QuestionKind.PlayFromPile:
                return Best(player => _table[player].KeepValue);
            case QuestionKind.CleanseAttack:
                return Best(GainOfCleansing);
            case QuestionKind.RedirectAttack:
                ScoreRedirect(active, out Player from);
                return from;
            case QuestionKind.RemoveCurse:
                return Best(player => player.Curses.Count, player => player.Curses.Count > 0);
            default:
                return null;
        }
    }

    private Player _firstHealed;

    public ShieldType ChooseShield(SimulatedSeat seat, CardData card)
    {
        Look();
        ShieldStrikeCardEffect strike = card.effects.OfType<ShieldStrikeCardEffect>().First();
        return (ShieldType)AttackTypes.Highest(type => ScoreStrike(seat, strike, (ShieldType)type));
    }

    public int ChooseOption(Question question, int options)
    {
        SimulatedSeat asked = question.Hero != null ? _table[question.Hero] : null;
        switch (question.Kind)
        {
            case QuestionKind.Fire:
                CardData top = asked.DrawPile.Count > 0 ? asked.DrawPile[^1] : null;
                // Losing a weak card hurts less than losing health.
                return asked.Player.Health <= 6 || top == null || GetWorth(top) < asked.KeepValue * 1.3f ? 0 : 1;
            case QuestionKind.HandCards:
                return Math.Min(asked.Hand.Count, options - 1);
            case QuestionKind.DwarfAttack:
                return DwarfCards(asked).Any() ? 0 : 1;
            case QuestionKind.BossChoice:
                Look();
                _state.ActiveHero = asked.Player;
                return Enumerable.Range(0, options).Highest(i => -question.Outcomes[i].Sum(effect => Cost(asked, effect)));
            case QuestionKind.PreventAbility:
            case QuestionKind.CurseToRemove:
                return 0;
            case QuestionKind.PreventLoss:
                return question.Amount >= asked.Player.Health || question.Amount >= (_tactic.ProtectsFirst ? 3 : 4) ? 0 : 1;
            case QuestionKind.TokenToRemove:
                return Enumerable.Range(0, options).Highest(i => TokenCost(asked.Player, question.Tokens[i]));
            case QuestionKind.TokenToTake:
                return Enumerable.Range(0, options).Highest(i => -TokenCost(asked.Player, question.Tokens[i]));
            // The first answer costs cards from the hand, the second one health.
            case QuestionKind.HandCardsOrElse:
                return Math.Min(asked.Hand.Count(card => !_table.Cards.IsSlime(card)), options - 1);
            // New bosses may ask something else; nobody knows the best answer.
            default:
                return _random.Range(0, options);
        }
    }

    // Null as long as the group does not own it.
    public CardData Waterskin { get; set; }

    // What the ability of the dwarf allows: an attack from the hand or the waterskin. Panic would
    // turn the attack into a random card.
    public IEnumerable<CardData> DwarfCards(SimulatedSeat seat)
    {
        IEnumerable<CardData> cards = seat.Player.GetTokens(StatusEffectType.Panic) > 0
            ? Enumerable.Empty<CardData>()
            : seat.Hand.Where(card => card.Contains(CardKind.Attack));
        return Waterskin != null && seat.Player.Health < seat.Player.MaxHealth ? cards.Append(Waterskin) : cards;
    }
}
