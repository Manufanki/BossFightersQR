using System;
using System.Collections.Generic;
using System.Linq;

// Reports battle events to the triggers configured on BossData and raises due ones. The
// conditions live in the trigger and condition classes, the behaviour in the effect classes.
public class BossAbilitySystem
{
    // Abilities may set off each other. Data that never ends must not freeze the game.
    private const int DeepestChain = 20;

    private readonly BossController _boss;
    private readonly HeroTracker _heroes;
    private readonly Func<Player> _getCurrentPlayer;
    private readonly Func<int> _getRound;
    private readonly Action<BossTrigger, BattleEvent> _onTriggerDue;
    private readonly Action<BossTrigger> _onTriggerPrevented;
    private readonly IBossInteraction _interaction;
    private readonly IRandom _random;
    private int _preventedRecurring;
    private int _chain;
    private readonly HashSet<BossTrigger> _firedThisFight = new HashSet<BossTrigger>();
    private readonly HashSet<BossTrigger> _firedSinceRefill = new HashSet<BossTrigger>();
    private readonly Dictionary<(BossTrigger, Player), int> _lastRoundFired = new Dictionary<(BossTrigger, Player), int>();

    public BossAbilitySystem(BossController boss, HeroTracker heroes, Func<Player> getCurrentPlayer,
        Func<int> getRound, Action<BossTrigger, BattleEvent> onTriggerDue, Action<BossTrigger> onTriggerPrevented,
        IBossInteraction interaction, IRandom random)
    {
        _boss = boss;
        _heroes = heroes;
        _getCurrentPlayer = getCurrentPlayer;
        _getRound = getRound;
        _onTriggerDue = onTriggerDue;
        _onTriggerPrevented = onTriggerPrevented;
        _interaction = interaction;
        _random = random;

        _boss.OnShieldDestroyed += (shield, mark) => Raise(new ShieldBrokenEvent(shield, mark));
        _boss.OnShieldsRefilled += _firedSinceRefill.Clear;
        _boss.OnHitTaken += (damage, type) => Raise(new BossHitEvent(damage, type));
        _boss.OnFormEntered += form => Raise(new FormEnteredEvent(form));
        _boss.OnPartHit += part => Raise(new PartHitEvent(part.Name));
        _boss.OnPartDefeated += part => Raise(new PartDefeatedEvent(part.Name));
        _boss.OnVariableChanged += (variable, before, now) => Raise(new VariableChangedEvent(variable, before, now));
    }

    // The next recurring ability does not happen.
    public void PreventNextRecurring() => _preventedRecurring++;

    // Returns how many abilities are due.
    public int Raise(BattleEvent battleEvent)
    {
        if (_boss.Data?.modularTriggers == null || _chain >= DeepestChain)
            return 0;

        _chain++;
        int due = 0;
        battleEvent.Hero ??= _getCurrentPlayer();
        var state = new BattleState(_getRound(), _boss.CurrentHP, _boss.MaxHP);
        var context = new EffectContext(this, battleEvent.Hero, string.Empty, BossSymbol.None);

        // Abilities see the fight as it was when the event happened, whatever the others change.
        BossTrigger[] matching = _boss.Data.modularTriggers.Where(trigger => trigger != null && MayFire(trigger, battleEvent.Hero)
            && trigger.Matches(battleEvent, state) && trigger.AreConditionsMet(context)).ToArray();
        foreach (BossTrigger trigger in matching)
        {
            _firedThisFight.Add(trigger);
            _firedSinceRefill.Add(trigger);
            _lastRoundFired[GetRoundKey(trigger, battleEvent.Hero)] = state.Round;
            if (trigger.IsRecurring && !trigger.silent && _preventedRecurring > 0)
            {
                _preventedRecurring--;
                _onTriggerPrevented(trigger);
            }
            else
            {
                due++;
                _onTriggerDue(trigger, battleEvent);
            }
        }
        _chain--;
        return due;
    }

    // False while a limit keeps the ability from happening again.
    public bool MayFire(BossTrigger trigger, Player hero)
    {
        if (trigger.limit == TriggerLimit.OncePerFight && _firedThisFight.Contains(trigger))
            return false;
        if (trigger.limit != TriggerLimit.None && _lastRoundFired.TryGetValue(GetRoundKey(trigger, hero), out int round) && round == _getRound())
            return false;

        switch (trigger.Repeat)
        {
            case TriggerRepeat.OncePerFight: return !_firedThisFight.Contains(trigger);
            case TriggerRepeat.OncePerShieldRefill: return !_firedSinceRefill.Contains(trigger);
            default: return true;
        }
    }

    private static (BossTrigger, Player) GetRoundKey(BossTrigger trigger, Player hero) =>
        (trigger, trigger.limit == TriggerLimit.OncePerHeroAndRound ? hero : null);

    // Rolls the targets and values of a due trigger exactly once, so the popup text and the
    // applied effects always agree.
    public PreparedBossTrigger Prepare(BossTrigger trigger, BattleEvent battleEvent)
    {
        var context = new EffectContext(this, battleEvent.Hero, trigger.triggerName, trigger.Symbol);
        List<PreparedBossEffect> effects = (trigger.effects ?? new List<BossEffect>())
            .Select(effect => effect?.Prepare(context) ?? new PreparedBossEffect(Texts.Get("Diese Fähigkeit enthält einen leeren Effekt.")))
            .ToList();
        return new PreparedBossTrigger(trigger.popupText, effects, context.Protect, trigger.showEffects);
    }

    private sealed class EffectContext : IBossEffectContext
    {
        private readonly BossAbilitySystem _system;
        private readonly Player _hero;
        private readonly string _title;
        private readonly BossSymbol _symbol;
        private readonly HashSet<Player> _protected;
        private readonly Dictionary<string, decimal> _expected = new Dictionary<string, decimal>();
        private readonly Dictionary<BossTargetMode, BossTargets> _targets = new Dictionary<BossTargetMode, BossTargets>();

        public BossController Boss => _system._boss;
        public HeroTracker Heroes => _system._heroes;
        public int Round => _system._getRound();
        public IRandom Random => _system._random;

        // Phases have no hero of their own, so the active one counts when the effect is prepared.
        public Player ActiveHero => _hero ?? _system._getCurrentPlayer();

        public EffectContext(BossAbilitySystem system, Player hero, string title, BossSymbol symbol, HashSet<Player> isProtected = null)
        {
            _system = system;
            _hero = hero;
            _title = title;
            _symbol = symbol;
            _protected = isProtected ?? new HashSet<Player>();
        }

        public void Protect(Player player) => _protected.Add(player);
        public bool IsProtected(Player player) => _protected.Contains(player);
        public IBossEffectContext ForHero(Player hero) => new EffectContext(_system, hero, _title, _symbol, _protected);

        public decimal GetVariable(string variable) =>
            _expected.TryGetValue(variable ?? string.Empty, out decimal value) ? value : Boss.GetVariable(variable);

        public void ExpectVariable(string variable, decimal value)
        {
            if (!string.IsNullOrEmpty(variable))
                _expected[variable] = value;
        }

        public void SetVariable(string variable, decimal value)
        {
            _expected.Remove(variable ?? string.Empty);
            Boss.SetVariable(variable, value);
        }

        public int Evaluate(BossEffectValue value) => value.Evaluate(this);

        public BossTargets GetTargets(BossTargetMode mode)
        {
            if (!_targets.TryGetValue(mode, out BossTargets targets))
                _targets[mode] = targets = mode.Resolve(Heroes, ActiveHero, Random, Boss.MarkedHero);
            return targets;
        }

        public void Tell(string message, Action onDismissed) => _system._interaction.Tell(_symbol, _title, message, onDismissed);
        public void Ask(string question, IReadOnlyList<ChoiceOption> options, Question about) => _system._interaction.Ask(_symbol, _title, question, options, about);
        public void ChooseHero(string prompt, Action<Player> onChosen) => _system._interaction.ChooseHero(_symbol, _title, prompt, onChosen);
        public void ExecutePlannedAttacks(bool planNewAttacks) => _system._interaction.ExecutePlannedAttacks(planNewAttacks);
    }
}
