using System;
using System.Collections.Generic;
using System.Linq;

// Reports battle events to the triggers configured on BossData and raises due ones. The
// conditions live in the trigger classes, the behaviour in the effect classes.
public class BossAbilitySystem
{
    private readonly BossController _boss;
    private readonly HeroTracker _heroes;
    private readonly Func<Player> _getCurrentPlayer;
    private readonly Func<int> _getRound;
    private readonly Action<BossTrigger> _onTriggerDue;
    private readonly Action<BossTrigger> _onTriggerPrevented;
    private readonly IRandom _random;
    private int _preventedRecurring;
    private readonly HashSet<BossTrigger> _firedThisFight = new HashSet<BossTrigger>();
    private readonly HashSet<BossTrigger> _firedSinceRefill = new HashSet<BossTrigger>();

    public BossAbilitySystem(BossController boss, HeroTracker heroes, Func<Player> getCurrentPlayer,
        Func<int> getRound, Action<BossTrigger> onTriggerDue, Action<BossTrigger> onTriggerPrevented, IRandom random)
    {
        _boss = boss;
        _heroes = heroes;
        _getCurrentPlayer = getCurrentPlayer;
        _getRound = getRound;
        _onTriggerDue = onTriggerDue;
        _onTriggerPrevented = onTriggerPrevented;
        _random = random;

        _boss.OnShieldDestroyed += shield => Raise(new ShieldBrokenEvent(shield));
        _boss.OnShieldsRefilled += _firedSinceRefill.Clear;
        _boss.OnHitTaken += damage => Raise(new BossHitEvent(damage));
    }

    // The next recurring ability does not happen.
    public void PreventNextRecurring() => _preventedRecurring++;

    public void Raise(BattleEvent battleEvent)
    {
        if (_boss.Data?.modularTriggers == null)
            return;

        var state = new BattleState(_getRound(), _boss.CurrentHP);
        foreach (BossTrigger trigger in _boss.Data.modularTriggers)
        {
            if (trigger == null || !MayFire(trigger) || !trigger.Matches(battleEvent, state))
                continue;

            _firedThisFight.Add(trigger);
            _firedSinceRefill.Add(trigger);
            if (trigger.IsRecurring && _preventedRecurring > 0)
            {
                _preventedRecurring--;
                _onTriggerPrevented(trigger);
            }
            else
            {
                _onTriggerDue(trigger);
            }
        }
    }

    private bool MayFire(BossTrigger trigger)
    {
        switch (trigger.Repeat)
        {
            case TriggerRepeat.OncePerFight: return !_firedThisFight.Contains(trigger);
            case TriggerRepeat.OncePerShieldRefill: return !_firedSinceRefill.Contains(trigger);
            default: return true;
        }
    }

    // Rolls the targets and values of a due trigger exactly once, so the popup text and the
    // applied effects always agree.
    public PreparedBossTrigger Prepare(BossTrigger trigger)
    {
        var context = new EffectContext(this);
        List<PreparedBossEffect> effects = (trigger.effects ?? new List<BossEffect>())
            .Select(effect => effect?.Prepare(context) ?? new PreparedBossEffect("Diese Fähigkeit enthält einen leeren Effekt."))
            .ToList();
        return new PreparedBossTrigger(trigger.popupText, effects, context.Protect);
    }

    private sealed class EffectContext : IBossEffectContext
    {
        private readonly BossAbilitySystem _system;
        private readonly HashSet<Player> _protected = new HashSet<Player>();
        private Player _randomPlayer;

        public BossController Boss => _system._boss;
        public HeroTracker Heroes => _system._heroes;

        public EffectContext(BossAbilitySystem system) => _system = system;

        public void Protect(Player player) => _protected.Add(player);
        public bool IsProtected(Player player) => _protected.Contains(player);

        public int Evaluate(BossEffectValue value) => value.Evaluate(
            _system._getRound(), _system._heroes.Players.Count, Math.Max(0, Boss.MaxHP - Boss.CurrentHP), _system._random);

        public Player ResolveTarget(BossTargetMode mode)
        {
            switch (mode)
            {
                case BossTargetMode.ActivePlayer: return _system._getCurrentPlayer();
                case BossTargetMode.RandomPlayer: return _randomPlayer ??= Boss.GetRandomPlayer();
                default: return null;
            }
        }
    }
}
