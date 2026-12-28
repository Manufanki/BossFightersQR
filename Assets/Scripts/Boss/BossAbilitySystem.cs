using System;
using System.Collections.Generic;
using UnityEngine;

// Executes the modular boss triggers configured on BossData: each trigger subclass has
// its own condition (round parity, HP threshold, shield-break event, heavy-hit reaction)
// and one event is raised per due trigger; GameSession shows the popup and applies effects.
public class BossAbilitySystem
{
    private readonly BossController _boss;
    private readonly IReadOnlyList<Player> _players;
    private readonly Func<Player> _getCurrentPlayer;
    private readonly Action<BossTrigger> _onTriggerDue;
    private readonly IRandom _random;
    private readonly HashSet<int> _firedOneShots = new HashSet<int>();
    private readonly HashSet<string> _firedThisPhase = new HashSet<string>();
    private readonly HashSet<int> _firedShieldBreaks = new HashSet<int>();

    public BossAbilitySystem(BossController boss, IReadOnlyList<Player> players, Func<Player> getCurrentPlayer, Action<BossTrigger> onTriggerDue, IRandom random)
    {
        _boss = boss;
        _players = players;
        _getCurrentPlayer = getCurrentPlayer;
        _onTriggerDue = onTriggerDue;
        _random = random;

        _boss.OnShieldDestroyed += HandleShieldDestroyed;
        _boss.OnShieldsRefilled += _firedShieldBreaks.Clear;
        _boss.OnHitTaken += HandleHitTaken;
    }

    // Shield-break triggers fire immediately when their shield is destroyed (unless the
    // destruction was suppressed, in which case the event never fires). Once per refill.
    private void HandleShieldDestroyed(DamageType type)
    {
        if (_boss.Data?.modularTriggers == null)
            return;

        for (int i = 0; i < _boss.Data.modularTriggers.Count; i++)
        {
            if (!(_boss.Data.modularTriggers[i] is BossShieldBrokenTrigger trigger) || trigger.shieldType != type)
                continue;

            if (_firedShieldBreaks.Contains(i))
                continue;

            _firedShieldBreaks.Add(i);
            _onTriggerDue(trigger);
        }
    }

    // Hit reaction triggers fire immediately when a single hit deals >= threshold damage.
    private void HandleHitTaken(int damage)
    {
        if (_boss.Data?.modularTriggers == null)
            return;

        for (int i = 0; i < _boss.Data.modularTriggers.Count; i++)
        {
            if (!(_boss.Data.modularTriggers[i] is BossHitReactionTrigger trigger) || damage < trigger.hitThreshold)
                continue;

            if (trigger.oneShot && _firedOneShots.Contains(i))
                continue;

            if (trigger.oneShot)
                _firedOneShots.Add(i);

            _onTriggerDue(trigger);
        }
    }

    public void EvaluatePhaseEntry(GamePhase phase, int round)
    {
        _firedThisPhase.Clear();

        if (_boss.Data == null || _boss.Data.modularTriggers == null)
            return;

        for (int i = 0; i < _boss.Data.modularTriggers.Count; i++)
        {
            BossTrigger trigger = _boss.Data.modularTriggers[i];
            if (!IsDue(trigger, i, phase, round))
                continue;

            _firedThisPhase.Add(Key(phase, i));
            if (IsOneShot(trigger))
                _firedOneShots.Add(i);

            _onTriggerDue(trigger);
        }
    }

    private bool IsDue(BossTrigger trigger, int index, GamePhase phase, int round)
    {
        if (trigger == null)
            return false;

        // Shield-break and hit-reaction triggers fire on their events (damage/break), never at phase entry.
        if (trigger is BossShieldBrokenTrigger || trigger is BossHitReactionTrigger)
            return false;

        if (IsOneShot(trigger) && _firedOneShots.Contains(index))
            return false;

        // Re-entry in the same phase (phase popups re-enter) must not refire a trigger.
        if (_firedThisPhase.Contains(Key(phase, index)))
            return false;

        switch (trigger)
        {
            case BossRoundTrigger roundTrigger:
                if (roundTrigger.phase != phase || round < roundTrigger.fromRound)
                    return false;

                switch (roundTrigger.timing)
                {
                    case BossTriggerTiming.EvenRounds:
                        return round % 2 == 0;
                    case BossTriggerTiming.OddRounds:
                        return round % 2 == 1;
                    case BossTriggerTiming.SpecificRound:
                        return round == roundTrigger.specificRound;
                    default:
                        return true;
                }

            case BossHealthTrigger healthTrigger:
                return healthTrigger.phase == phase && _boss.CurrentHP <= healthTrigger.hpAtOrBelow;

            default:
                return false;
        }
    }

    private static bool IsOneShot(BossTrigger trigger)
    {
        switch (trigger)
        {
            // HP thresholds and shield breaks are inherently one-time events.
            case BossHealthTrigger _:
            case BossShieldBrokenTrigger _:
                return true;
            case BossRoundTrigger roundTrigger:
                return roundTrigger.oneShot;
            case BossHitReactionTrigger hitTrigger:
                return hitTrigger.oneShot;
            default:
                return false;
        }
    }

    // Rolls the targets and values of a due trigger exactly once, so the popup text and the
    // applied effects always agree. A random hero is picked once for the whole trigger.
    public PreparedBossTrigger Prepare(BossTrigger trigger, int round)
    {
        var outcomes = new List<Outcome>();
        var randomPlayer = new Lazy<Player>(_boss.GetRandomPlayer);

        if (trigger.effects != null)
        {
            foreach (BossEffect effect in trigger.effects)
                outcomes.Add(PrepareEffect(effect, round, randomPlayer));
        }

        string summary = outcomes.Count > 0
            ? string.Join("\n", outcomes.ConvertAll(outcome => outcome.Text))
            : "Nothing happens.";
        string message = summary;
        if (!string.IsNullOrWhiteSpace(trigger.popupText))
        {
            // A configured text cannot know what was rolled, so rolled results are added to it.
            List<Outcome> rolled = outcomes.FindAll(outcome => outcome.IsRolled);
            message = trigger.popupText;
            foreach (Outcome outcome in rolled)
                message += "\n" + outcome.Text;
        }

        return new PreparedBossTrigger(message, summary, () =>
        {
            foreach (Outcome outcome in outcomes)
                outcome.Apply?.Invoke();
        });
    }

    private struct Outcome
    {
        public string Text;
        public bool IsRolled;
        public Action Apply;
    }

    private Outcome PrepareEffect(BossEffect effect, int round, Lazy<Player> randomPlayer)
    {
        switch (effect)
        {
            case BossAttackUpEffect attackUp:
            {
                int bonus = Evaluate(attackUp.amount, round);
                Player target = ResolveTarget(attackUp.targetMode, randomPlayer);
                return new Outcome
                {
                    Text = $"Boss attack damage increases by {bonus} for {DescribeTarget(attackUp.targetMode, target)}.",
                    IsRolled = IsRolled(attackUp.amount, attackUp.targetMode),
                    Apply = () =>
                    {
                        if (attackUp.targetMode == BossTargetMode.AllPlayers)
                            _boss.AddAttackBonus(bonus);
                        else
                            _boss.AddAttackBonusForPlayer(target, bonus);
                    }
                };
            }

            case BossDamagePlayersEffect damage:
            {
                int amount = Evaluate(damage.damage, round);
                Player target = ResolveTarget(damage.targetMode, randomPlayer);
                return new Outcome
                {
                    Text = $"{amount} damage to {DescribeTarget(damage.targetMode, target)}.",
                    IsRolled = IsRolled(damage.damage, damage.targetMode)
                };
            }

            case BossStatusPlayersEffect status:
            {
                int tokens = Evaluate(status.tokens, round);
                Player target = ResolveTarget(status.targetMode, randomPlayer);
                return new Outcome
                {
                    Text = $"{tokens} {status.statusEffect} token(s) to {DescribeTarget(status.targetMode, target)}.",
                    IsRolled = IsRolled(status.tokens, status.targetMode)
                };
            }

            case BossShieldUpEffect shieldUp:
            {
                int amount = Evaluate(shieldUp.amount, round);
                return new Outcome
                {
                    Text = $"Boss {shieldUp.shieldType} shield increases by {amount}.",
                    IsRolled = IsRolled(shieldUp.amount),
                    Apply = () => _boss.IncreaseShield(shieldUp.shieldType, amount)
                };
            }

            case BossPoisonEffect poison:
            {
                int tokens = Evaluate(poison.tokens, round);
                return new Outcome
                {
                    Text = $"Boss gains {tokens} poison token(s).",
                    IsRolled = IsRolled(poison.tokens),
                    Apply = () => _boss.AddPoisonTokens(tokens)
                };
            }

            case BossHealEffect heal:
            {
                int amount = Evaluate(heal.amount, round);
                return new Outcome
                {
                    Text = $"Boss recovers {amount} HP.",
                    IsRolled = IsRolled(heal.amount),
                    Apply = () => _boss.Heal(amount)
                };
            }

            case null:
                return new Outcome { Text = "Boss trigger contains an empty effect entry." };

            default:
                return new Outcome { Text = $"Unhandled boss effect: {effect.GetType().Name}" };
        }
    }

    private int Evaluate(BossEffectValue value, int round)
    {
        int missingHP = Mathf.Max(0, _boss.MaxHP - _boss.CurrentHP);
        return value.Evaluate(round, _players.Count, missingHP, _random);
    }

    private static bool IsRolled(BossEffectValue value, BossTargetMode targetMode = BossTargetMode.AllPlayers) =>
        value.mode == BossEffectValue.Mode.RandomRange || targetMode == BossTargetMode.RandomPlayer;

    private Player ResolveTarget(BossTargetMode mode, Lazy<Player> randomPlayer)
    {
        switch (mode)
        {
            case BossTargetMode.ActivePlayer: return _getCurrentPlayer();
            case BossTargetMode.RandomPlayer: return randomPlayer.Value;
            default: return null;
        }
    }

    private static string DescribeTarget(BossTargetMode mode, Player target)
    {
        if (mode == BossTargetMode.AllPlayers)
            return "all heroes";

        return target != null ? $"Player {target.PlayerNumber}" : "the active player";
    }

    private static string Key(GamePhase phase, int index) => $"{phase}:{index}";
}
