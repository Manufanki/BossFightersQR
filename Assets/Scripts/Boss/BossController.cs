using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Runtime state and behaviour for a boss fight, initialized from a BossData asset.
// Hero health is handled by HeroTracker; this class only tracks the boss itself and the
// attacks it plans. Forms, parts, marks and variables are in BossController.Body.cs.
public partial class BossController
{
    private readonly IRandom _random;
    private readonly ShieldSet _shields = new ShieldSet();
    private readonly HashSet<ShieldType> _disarmedShieldTriggers = new HashSet<ShieldType>();
    private readonly Dictionary<ShieldType, int> _poisonOnShieldBreak = new Dictionary<ShieldType, int>();
    private int _damagePerPoisonToken = 1;
    private int _nextAttackReduction;

    // Bonuses for the running round, waiting until its attacks are planned.
    private readonly Dictionary<Player, int> _roundBonus = new Dictionary<Player, int>();
    private int _round = 1;
    private bool _isPlanned;
    private BossData _data;
    private IReadOnlyList<Player> _players = new List<Player>();

    public BossData Data => _data;
    public string BossName { get; private set; }
    public int CurrentHP { get; private set; }
    public int MaxHP { get; private set; }
    public Difficulty Difficulty { get; private set; } = Difficulty.Advanced;
    public int AttackBonusDamage { get; private set; }
    public int PoisonTokens { get; private set; }

    // What the boss loses if every poison token deals its damage once.
    public int PoisonDamage => PoisonTokens * _damagePerPoisonToken;
    public List<PlannedBossAttack> PlannedAttacks { get; } = new List<PlannedBossAttack>();
    public bool IsDefeated => CurrentHP <= 0;

    public event Action<int, int> OnHPChanged;
    public event Action<int> OnPoisonTokensChanged;
    public event Action<ShieldType, int> OnShieldChanged;
    // The mark tells which effect the shield carried.
    public event Action<ShieldType, ShieldMark> OnShieldDestroyed;
    // Fired for every broken shield, also if its effect is suppressed.
    public event Action<ShieldType> OnShieldBroken;
    public event Action OnShieldsRefilled;
    public event Action<PlannedBossAttack> OnBossAttackPlanned;
    public event Action<Player, int> OnPlayerAttackDamageChanged;
    // Fired for every hit taken, with the damage dealt (drives modular hit-threshold triggers).
    public event Action<int, DamageType> OnHitTaken;
    // Fired before a hit changes anything, also if the boss is immune (drives the attack animations).
    public event Action<DamageType, DamageSource> OnHitIncoming;
    // Fired if the boss is immune to an attack in its current form.
    public event Action<DamageType> OnHitIgnored;

    public BossController(IRandom random)
    {
        _random = random;
        _shields.OnChanged += (type, value) => OnShieldChanged?.Invoke(type, value);
    }

    public void Initialize(BossData data, Difficulty difficulty = Difficulty.Advanced)
    {
        _data = data;
        Difficulty = difficulty;
        BossName = data.bossName;
        MaxHP = data.GetMaxHP(difficulty, _players.Count);
        CurrentHP = MaxHP;
        _shields.Refill(default);
        AttackBonusDamage = 0;
        PoisonTokens = 0;
        _damagePerPoisonToken = 1;
        _nextAttackReduction = 0;
        _round = 1;
        _isPlanned = false;
        _roundBonus.Clear();
        PlannedAttacks.Clear();
        ResetBody();

        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }

    public void SetPlayers(IReadOnlyList<Player> players)
    {
        _players = players ?? new List<Player>();
    }

    // Refills shields to the starting values of the current form (called each Planning Phase).
    public void ResetShields(int round = 1)
    {
        if (_data == null)
            return;

        _round = round;
        _isPlanned = false;
        ResetRoundVariables();
        RefillShields();
    }

    private void RefillShields()
    {
        _disarmedShieldTriggers.Clear();
        _poisonOnShieldBreak.Clear();
        BossShieldSet start = Form != null ? Form.shields : _data.initialShields;
        BossShieldRules rules = Form != null ? Form.shieldRules : _data.shieldRules;
        _shields.Refill(new BossShieldSet
        {
            melee = RollShield(start.melee, rules),
            ranged = RollShield(start.ranged, rules),
            magic = RollShield(start.magic, rules)
        });
        MarkShields(rules);
        OnShieldsRefilled?.Invoke();
    }

    private int RollShield(int startingValue, BossShieldRules rules) =>
        rules.Roll(rules.scalesWithHeroes ? _data.ScaleForHeroes(startingValue, _players.Count) : startingValue, _round, _random);

    // Plans the attacks of the round (called each Planning Phase). Every hero has at most one.
    public void PlanAttacks()
    {
        PlannedAttacks.Clear();
        _isPlanned = true;

        List<BossAttack> choices = GetAvailableAttacks();
        if (choices.Count > 0 && _players.Count > 0 && _data.attackSelection != BossAttackSelection.OnlyByAbilities)
        {
            if (_data.attackSelection == BossAttackSelection.OnePerHero)
            {
                foreach (Player player in _players)
                    Plan(Draw(choices), player);
            }
            else
            {
                BossAttack chosen = Draw(choices);
                foreach (Player target in ResolveTargets(chosen))
                    Plan(chosen, target);
            }
        }
        _nextAttackReduction = 0;
        _roundBonus.Clear();
    }

    // Plans an attack against a hero who has none yet. Otherwise the planned one gets stronger.
    public void Threaten(Player target, int increase)
    {
        if (GetPlannedAttack(target) != null)
        {
            AddAttackBonusForPlayer(target, increase);
            return;
        }

        List<BossAttack> choices = GetAvailableAttacks();
        if (choices.Count > 0)
            Plan(Draw(choices), target);
    }

    private void Plan(BossAttack chosen, Player target)
    {
        if (chosen.IsHarmless)
            return;

        int bonus = AttackBonusDamage + (Form?.attackBonus ?? 0) + GetRoundBonus(target)
            + _data.attackPerDifficulty * Math.Max(0, Difficulty - Difficulty.Advanced);
        int damage = _random.Range(chosen.minDamage, chosen.maxDamage + 1) + bonus;
        var planned = new PlannedBossAttack(chosen, target, Math.Max(0, damage));
        planned.ReduceDamage(_nextAttackReduction);
        if (planned.Damage == 0)
            planned.RemoveStatusEffect();
        PlannedAttacks.Add(planned);
        OnBossAttackPlanned?.Invoke(planned);
        OnPlayerAttackDamageChanged?.Invoke(target, planned.Damage);
    }

    private List<BossAttack> GetAvailableAttacks()
    {
        if (_data == null)
            return new List<BossAttack>();

        List<BossAttack> attacks = Form != null && Form.attacks.Count > 0 ? Form.attacks : _data.attacks;
        return (attacks ?? new List<BossAttack>()).Where(attack => attack.IsAvailable(_round, Difficulty)).ToList();
    }

    private BossAttack Draw(List<BossAttack> choices)
    {
        int roll = _random.Range(0, choices.Sum(attack => Math.Max(1, attack.weight)));
        foreach (BossAttack attack in choices)
        {
            roll -= Math.Max(1, attack.weight);
            if (roll < 0)
                return attack;
        }
        return choices[choices.Count - 1];
    }

    private List<Player> ResolveTargets(BossAttack attack)
    {
        if (attack.target == BossAttackTarget.SingleRandomPlayer)
            return new List<Player> { _players[_random.Range(0, _players.Count)] };
        return new List<Player>(_players);
    }

    // The attacks are over. Changes from now on belong to the next plan.
    public void FinishAttacks() => _isPlanned = false;

    // Takes the planned attacks away, e.g. because the boss strikes early.
    public IReadOnlyList<PlannedBossAttack> TakePlannedAttacks()
    {
        PlannedBossAttack[] attacks = PlannedAttacks.ToArray();
        PlannedAttacks.Clear();
        foreach (PlannedBossAttack attack in attacks)
            OnPlayerAttackDamageChanged?.Invoke(attack.Target, 0);
        return attacks;
    }

    // Lowers every attack of the next plan.
    public void ReduceNextAttacks(int amount) => _nextAttackReduction += Mathf.Max(0, amount);

    // Protection effects reduce the boss attack against the given hero (floored at 0). True if
    // this blocked the attack completely.
    public bool ReducePlayerAttackDamage(Player target, int amount)
    {
        PlannedBossAttack attack = GetPlannedAttack(target);
        if (attack == null || amount <= 0)
            return false;

        bool wasThreat = attack.Damage > 0;
        attack.ReduceDamage(amount);
        OnPlayerAttackDamageChanged?.Invoke(target, attack.Damage);
        return wasThreat && attack.Damage == 0;
    }

    // The attack against one hero hits another one instead, whose own attack is dropped.
    public void RedirectAttack(Player from, Player to)
    {
        PlannedBossAttack attack = GetPlannedAttack(from);
        if (attack == null || from == to)
            return;

        PlannedAttacks.Remove(GetPlannedAttack(to));
        attack.Redirect(to);
        OnPlayerAttackDamageChanged?.Invoke(from, 0);
        OnPlayerAttackDamageChanged?.Invoke(to, attack.Damage);
    }

    public PlannedBossAttack GetPlannedAttack(Player player)
    {
        foreach (PlannedBossAttack attack in PlannedAttacks)
        {
            if (attack.Target == player)
                return attack;
        }
        return null;
    }

    // Cleanse removes the status effect of the boss attack against the given hero.
    public void RemovePlayerAttackStatusEffect(Player target)
    {
        PlannedBossAttack attack = GetPlannedAttack(target);
        if (attack == null)
            return;

        attack.RemoveStatusEffect();
        OnPlayerAttackDamageChanged?.Invoke(target, attack.Damage);
    }

    public void AddPoisonTokens(int amount)
    {
        if (amount <= 0)
            return;

        PoisonTokens += amount;
        OnPoisonTokensChanged?.Invoke(PoisonTokens);
    }

    public void AddAttackBonus(int amount)
    {
        if (amount <= 0)
            return;

        AttackBonusDamage += amount;
        foreach (PlannedBossAttack attack in PlannedAttacks)
        {
            attack.IncreaseDamage(amount);
            OnPlayerAttackDamageChanged?.Invoke(attack.Target, attack.Damage);
        }
    }

    // For the rest of the fight.
    public void ReduceAttackBonus(int amount)
    {
        if (amount <= 0)
            return;

        AttackBonusDamage -= amount;
        ReducePlannedAttacks(_players, amount);
    }

    public void AddAttackBonusForPlayer(Player target, int amount)
    {
        if (target == null || amount <= 0)
            return;

        if (!_isPlanned)
        {
            _roundBonus[target] = GetRoundBonus(target) + amount;
            return;
        }

        PlannedBossAttack attack = GetPlannedAttack(target);
        if (attack != null)
        {
            attack.IncreaseDamage(amount);
            OnPlayerAttackDamageChanged?.Invoke(target, attack.Damage);
        }
    }

    // Only this round, or the next one if the attacks of this round are over.
    public void ReduceAttacksThisRound(IEnumerable<Player> targets, int amount)
    {
        if (amount <= 0)
            return;

        if (_isPlanned)
            ReducePlannedAttacks(targets, amount);
        else
            foreach (Player target in targets)
                _roundBonus[target] = GetRoundBonus(target) - amount;
    }

    private void ReducePlannedAttacks(IEnumerable<Player> targets, int amount)
    {
        foreach (Player target in targets)
            ReducePlayerAttackDamage(target, amount);
    }

    private int GetRoundBonus(Player player) => _roundBonus.TryGetValue(player, out int bonus) ? bonus : 0;

    public int GetShield(ShieldType type) => _shields[type];

    public void IncreaseShield(ShieldType type, int amount) => _shields.Increase(type, amount);

    // Changes a shield without breaking it, so its effect does not happen.
    public void SetShield(ShieldType type, int value)
    {
        _shields.Set(type, value);
        // A shield that is gone has nothing left to warn of.
        if (_shields[type] == 0)
            SetShieldMark(type, ShieldMark.None);
    }

    // Restores HP directly, capped at max HP.
    public void Heal(int amount)
    {
        if (amount <= 0)
            return;

        CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }

    public Player GetRandomPlayer()
    {
        if (_players == null || _players.Count == 0)
            return null;

        return _players[_random.Range(0, _players.Count)];
    }

    // From now on every poison token deals more damage.
    public void AddPoisonDamage(int amountPerToken) => _damagePerPoisonToken += Mathf.Max(0, amountPerToken);

    public void ClearPoison() => ReducePoison(PoisonTokens);

    public void ReducePoison(int amount)
    {
        if (amount <= 0 || PoisonTokens == 0)
            return;

        PoisonTokens = Mathf.Max(0, PoisonTokens - amount);
        OnPoisonTokensChanged?.Invoke(PoisonTokens);
    }

    // Called each Status phase: every poison token deals its damage to the boss's HP.
    public void TickPoison()
    {
        LoseHP(PoisonDamage);
    }

    // Damages only the given shield (no HP overflow). Fires its destroy trigger unless disarmed.
    public void DamageShield(ShieldType type, int amount)
    {
        if (amount > 0)
            HitShield(type, amount);
    }

    // Returns the damage that exceeds the shield.
    private int HitShield(ShieldType type, int amount, bool ignoreShieldEffect = false)
    {
        int overflow = _shields.Absorb(type, amount, out bool destroyed);
        if (destroyed)
            HandleShieldDestroyed(type, ignoreShieldEffect);
        return overflow;
    }

    // Arms the shield: breaking it adds the given poison tokens once (consumed on break).
    public void ArmShieldBreakPoison(ShieldType type, int amount)
    {
        if (amount > 0)
            _poisonOnShieldBreak[type] = amount;
    }

    // The next destruction of this shield fires no shield trigger (consumed on use).
    public void DisarmShieldTrigger(ShieldType type)
    {
        _disarmedShieldTriggers.Add(type);
    }

    private void HandleShieldDestroyed(ShieldType type, bool ignoreShieldEffect)
    {
        ShieldMark mark = GetShieldMark(type);
        SetShieldMark(type, ShieldMark.None);
        OnShieldBroken?.Invoke(type);

        // Disarmed shields (Shield Strike suppress) do not raise the destroy event.
        if (_disarmedShieldTriggers.Remove(type))
            return;

        if (!ignoreShieldEffect)
            OnShieldDestroyed?.Invoke(type, mark);

        if (_poisonOnShieldBreak.TryGetValue(type, out int poison))
        {
            _poisonOnShieldBreak.Remove(type);
            AddPoisonTokens(poison);
        }
    }

    // Applies damage of the given type: shield absorbs first, any overflow hits HP. Returns the
    // lost HP. With ignoreShieldEffect, a broken shield fires no shield trigger. A part may take
    // the overflow instead of the boss.
    public int TakeDamage(int amount, DamageType type, bool ignoreShieldEffect = false, DamageSource source = DamageSource.Attack)
    {
        if (amount <= 0)
            return 0;

        OnHitIncoming?.Invoke(type, source);
        if (IsImmuneTo(type))
        {
            OnHitIgnored?.Invoke(type);
            return 0;
        }

        int hpBefore = CurrentHP;
        BossPart part = null;

        // Poison does not touch shields or HP now; it adds tokens that tick each Status phase.
        if (type == DamageType.Poison)
        {
            AddPoisonTokens(amount);
        }
        else
        {
            // True damage has no matching shield and hits HP directly.
            int hpDamage = type.TryGetShield(out ShieldType shield) ? HitShield(shield, amount, ignoreShieldEffect) : amount;
            if (hpDamage > 0 && type.IsAttack())
                part = HitPart(ref hpDamage, type, source);
            LoseHP(hpDamage);
        }

        int lost = hpBefore - CurrentHP;
        OnHitTaken?.Invoke(amount, type);
        if (part != null)
            ReportPartHit(part);
        return lost;
    }

    // Loses health without being hit, e.g. through poison.
    public void LoseHP(int amount)
    {
        if (amount <= 0)
            return;

        CurrentHP = Mathf.Max(0, CurrentHP - amount);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }
}
