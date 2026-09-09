using System;
using System.Collections.Generic;
using UnityEngine;

// Executes the modular boss triggers configured on BossData: each trigger subclass has
// its own condition (round parity, HP threshold, shield-break event, heavy-hit reaction)
// and one event is raised per due trigger; GameManager shows the popup and applies effects.
public class BossAbilitySystem
{
    private readonly BossController _boss;
    private readonly IReadOnlyList<Player> _players;
    private readonly Func<Player> _getCurrentPlayer;
    private readonly Action<BossTrigger> _onTriggerDue;
    private readonly HashSet<int> _firedOneShots = new HashSet<int>();
    private readonly HashSet<string> _firedThisPhase = new HashSet<string>();
    private readonly HashSet<int> _firedShieldBreaks = new HashSet<int>();

    public BossAbilitySystem(BossController boss, IReadOnlyList<Player> players, Func<Player> getCurrentPlayer, Action<BossTrigger> onTriggerDue)
    {
        _boss = boss;
        _players = players;
        _getCurrentPlayer = getCurrentPlayer;
        _onTriggerDue = onTriggerDue;

        _boss.OnShieldDestroyed += HandleShieldDestroyed;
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

    // Clears round-scoped condition state (call on Action phase entry).
    public void ResetRound()
    {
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

    // Executes all effects of a fired trigger against the boss and the players.
    public void ApplyEffects(BossTrigger trigger, int round, Action<string> log)
    {
        if (trigger?.effects == null)
            return;

        foreach (BossEffect effect in trigger.effects)
            ApplyEffect(effect, round, log);
    }

    private int Evaluate(BossEffectValue value, int round)
    {
        int playerCount = _players?.Count ?? 1;
        int missingHP = Mathf.Max(0, _boss.MaxHP - _boss.CurrentHP);
        return value.Evaluate(round, playerCount, missingHP);
    }

    private string ResolveTargetDescription(BossTargetMode mode)
    {
        switch (mode)
        {
            case BossTargetMode.ActivePlayer:
                Player current = _getCurrentPlayer?.Invoke();
                return current != null ? $"Player {current.PlayerNumber}" : "Active player";
            case BossTargetMode.RandomPlayer:
                Player random = _boss.GetRandomPlayer();
                return random != null ? $"Player {random.PlayerNumber}" : "One hero";
            case BossTargetMode.AllPlayers:
            default:
                return "All heroes";
        }
    }

    private void ApplyEffect(BossEffect effect, int round, Action<string> log)
    {
        switch (effect)
        {
            case BossAttackUpEffect attackUp:
                int bonus = Evaluate(attackUp.amount, round);
                string attackTargets = ResolveTargetDescription(attackUp.targetMode);
                switch (attackUp.targetMode)
                {
                    case BossTargetMode.ActivePlayer:
                        Player active = _getCurrentPlayer?.Invoke();
                        if (active != null)
                            _boss.AddAttackBonusForPlayer(active, bonus);
                        break;
                    case BossTargetMode.RandomPlayer:
                        Player random = _boss.GetRandomPlayer();
                        if (random != null)
                            _boss.AddAttackBonusForPlayer(random, bonus);
                        break;
                    case BossTargetMode.AllPlayers:
                    default:
                        _boss.AddAttackBonus(bonus);
                        break;
                }
                log?.Invoke($"Boss attack damage increased by {bonus} for {attackTargets}.");
                break;

            case BossDamagePlayersEffect damage:
                int damageAmount = Evaluate(damage.damage, round);
                string damageTargets = ResolveTargetDescription(damage.targetMode);
                log?.Invoke($"{damageTargets} take {damageAmount} damage on their counter(s).");
                break;

            case BossStatusPlayersEffect status:
                int tokens = Evaluate(status.tokens, round);
                string statusTargets = ResolveTargetDescription(status.targetMode);
                log?.Invoke($"{statusTargets} gain {tokens} {status.statusEffect} token(s) on their counter(s).");
                break;

            case BossShieldUpEffect shieldUp:
                int shieldAmount = Evaluate(shieldUp.amount, round);
                _boss.IncreaseShield(shieldUp.shieldType, shieldAmount);
                log?.Invoke($"Boss {shieldUp.shieldType} shield increased by {shieldAmount} to {_boss.GetShield(shieldUp.shieldType)}.");
                break;

            case BossPoisonEffect poison:
                int poisonTokens = Evaluate(poison.tokens, round);
                _boss.AddPoisonTokens(poisonTokens);
                log?.Invoke($"Boss gains {poisonTokens} poison token(s).");
                break;

            case BossHealEffect heal:
                int healAmount = Evaluate(heal.amount, round);
                _boss.Heal(healAmount);
                log?.Invoke($"Boss recovers {healAmount} HP.");
                break;

            case null:
                log?.Invoke("Boss trigger contains an empty effect entry.");
                break;

            default:
                log?.Invoke($"Unhandled boss effect: {effect.GetType().Name}");
                break;
        }
    }

    // Popup shown for a fired trigger: configured text, or a summary of its effects.
    public static string DescribeTrigger(BossTrigger trigger)
    {
        if (!string.IsNullOrWhiteSpace(trigger.popupText))
            return trigger.popupText;

        var parts = new List<string>();
        if (trigger.effects != null)
        {
            foreach (BossEffect effect in trigger.effects)
            {
                switch (effect)
                {
                    case BossAttackUpEffect e: parts.Add($"+{e.amount} attack damage to {DescribeTarget(e.targetMode)}"); break;
                    case BossDamagePlayersEffect e: parts.Add($"{e.damage} damage to {DescribeTarget(e.targetMode)}"); break;
                    case BossStatusPlayersEffect e: parts.Add($"{e.tokens} {e.statusEffect} token(s) to {DescribeTarget(e.targetMode)}"); break;
                    case BossShieldUpEffect e: parts.Add($"+{e.amount} {e.shieldType} shield"); break;
                    case BossPoisonEffect e: parts.Add($"+{e.tokens} poison token(s)"); break;
                    case BossHealEffect e: parts.Add($"boss heals {e.amount} HP"); break;
                }
            }
        }
        return parts.Count > 0 ? string.Join(", ", parts) : "Nothing happens.";
    }

    private static string DescribeTarget(BossTargetMode mode)
    {
        switch (mode)
        {
            case BossTargetMode.ActivePlayer: return "active player";
            case BossTargetMode.RandomPlayer: return "one hero";
            case BossTargetMode.AllPlayers:
            default:
                return "all heroes";
        }
    }

    private static string Key(GamePhase phase, int index) => $"{phase}:{index}";
}
