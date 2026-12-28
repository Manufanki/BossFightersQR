using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class BossRuleRegistry
{
    private readonly Dictionary<string, Action<BossEffectDefinition, ExecutionContext>> _executors = new Dictionary<string, Action<BossEffectDefinition, ExecutionContext>>(StringComparer.Ordinal);
    private readonly Dictionary<string, Func<BossEffectDefinition, string>> _summaries = new Dictionary<string, Func<BossEffectDefinition, string>>(StringComparer.Ordinal);

    public BossRuleRegistry()
    {
        Register(BossEffectTypes.AttackUp, ExecuteAttackUp, effect => $"+{effect.value} attack damage to {DescribeTarget(effect.targetMode)}");
        Register(BossEffectTypes.DamagePlayers, ExecuteDamagePlayers, effect => $"{effect.value} damage to {DescribeTarget(effect.targetMode)}");
        Register(BossEffectTypes.StatusPlayers, ExecuteStatusPlayers, effect => $"{effect.value} {effect.statusType} token(s) to {DescribeTarget(effect.targetMode)}");
        Register(BossEffectTypes.ShieldUp, ExecuteShieldUp, effect => $"+{effect.value} {effect.damageType} shield");
        Register(BossEffectTypes.Poison, ExecutePoison, effect => $"+{effect.value} poison token(s)");
        Register(BossEffectTypes.Heal, ExecuteHeal, effect => $"boss heals {effect.value} HP");
        Register(BossEffectTypes.DamageBoss, ExecuteDamageBoss, effect => $"boss takes {effect.value} {effect.damageType} damage");
    }

    public void Execute(BossEffectDefinition effect, ExecutionContext context)
    {
        if (effect == null)
        {
            context.Log?.Invoke("Boss rule contains an empty effect entry.");
            return;
        }
        if (_executors.TryGetValue(effect.type ?? string.Empty, out Action<BossEffectDefinition, ExecutionContext> execute))
            execute(effect, context);
        else
            context.Log?.Invoke($"Unhandled boss effect type: {effect.type}");
    }

    public string DescribeRule(BossRuleDefinition rule)
    {
        if (rule == null)
            return "Nothing happens.";
        if (!string.IsNullOrWhiteSpace(rule.popupText))
            return rule.popupText;

        var parts = new List<string>();
        if (rule.effects != null)
        {
            foreach (BossEffectDefinition effect in rule.effects)
            {
                string summary = DescribeEffect(effect);
                if (!string.IsNullOrEmpty(summary))
                    parts.Add(summary);
            }
        }
        return parts.Count > 0 ? string.Join(", ", parts) : "Nothing happens.";
    }

    public string DescribeEffect(BossEffectDefinition effect)
    {
        if (effect == null)
            return null;
        return _summaries.TryGetValue(effect.type ?? string.Empty, out Func<BossEffectDefinition, string> summarize)
            ? summarize(effect)
            : $"Unknown effect ({effect.type})";
    }

    private void Register(string type, Action<BossEffectDefinition, ExecutionContext> execute, Func<BossEffectDefinition, string> summarize)
    {
        _executors[type] = execute;
        _summaries[type] = summarize;
    }

    private static void ExecuteAttackUp(BossEffectDefinition effect, ExecutionContext context)
    {
        int amount = context.Evaluate(effect.value);
        Player target = ResolveSingleTarget(effect.targetMode, context);
        if (effect.targetMode == BossTargetMode.AllPlayers)
            context.Boss.AddAttackBonus(amount);
        else if (target != null)
            context.Boss.AddAttackBonusForPlayer(target, amount);
        context.Log?.Invoke($"Boss attack damage increased by {amount} for {DescribeResolvedTarget(effect.targetMode, target)}.");
    }

    private static void ExecuteDamagePlayers(BossEffectDefinition effect, ExecutionContext context)
    {
        int amount = context.Evaluate(effect.value);
        Player target = ResolveSingleTarget(effect.targetMode, context);
        context.Log?.Invoke($"{DescribeResolvedTarget(effect.targetMode, target)} take {amount} damage on their counter(s).");
    }

    private static void ExecuteStatusPlayers(BossEffectDefinition effect, ExecutionContext context)
    {
        int amount = context.Evaluate(effect.value);
        Player target = ResolveSingleTarget(effect.targetMode, context);
        context.Log?.Invoke($"{DescribeResolvedTarget(effect.targetMode, target)} gain {amount} {effect.statusType} token(s) on their counter(s).");
    }

    private static void ExecuteShieldUp(BossEffectDefinition effect, ExecutionContext context)
    {
        int amount = context.Evaluate(effect.value);
        context.Boss.IncreaseShield(effect.damageType, amount);
        context.Log?.Invoke($"Boss {effect.damageType} shield increased by {amount} to {context.Boss.GetShield(effect.damageType)}.");
    }

    private static void ExecutePoison(BossEffectDefinition effect, ExecutionContext context)
    {
        int amount = context.Evaluate(effect.value);
        context.Boss.AddPoisonTokens(amount);
        context.Log?.Invoke($"Boss gains {amount} poison token(s).");
    }

    private static void ExecuteHeal(BossEffectDefinition effect, ExecutionContext context)
    {
        int amount = context.Evaluate(effect.value);
        context.Boss.Heal(amount);
        context.Log?.Invoke($"Boss recovers {amount} HP.");
    }

    private static void ExecuteDamageBoss(BossEffectDefinition effect, ExecutionContext context)
    {
        int amount = context.Evaluate(effect.value);
        context.Boss.TakeDamage(amount, effect.damageType);
        context.Log?.Invoke($"Boss takes {amount} {effect.damageType} damage.");
    }

    private static Player ResolveSingleTarget(BossTargetMode mode, ExecutionContext context)
    {
        switch (mode)
        {
            case BossTargetMode.ActivePlayer: return context.GetCurrentPlayer?.Invoke();
            case BossTargetMode.RandomPlayer: return context.Boss.GetRandomPlayer();
            default: return null;
        }
    }

    private static string DescribeResolvedTarget(BossTargetMode mode, Player target)
    {
        if (mode == BossTargetMode.AllPlayers)
            return "All heroes";
        return target != null ? $"Player {target.PlayerNumber}" : DescribeTarget(mode);
    }

    private static string DescribeTarget(BossTargetMode mode)
    {
        switch (mode)
        {
            case BossTargetMode.ActivePlayer: return "active player";
            case BossTargetMode.RandomPlayer: return "one hero";
            default: return "all heroes";
        }
    }

    public sealed class ExecutionContext
    {
        public BossController Boss { get; }
        public IReadOnlyList<Player> Players { get; }
        public Func<Player> GetCurrentPlayer { get; }
        public int Round { get; }
        public Action<string> Log { get; }

        public ExecutionContext(BossController boss, IReadOnlyList<Player> players, Func<Player> getCurrentPlayer, int round, Action<string> log)
        {
            Boss = boss;
            Players = players;
            GetCurrentPlayer = getCurrentPlayer;
            Round = round;
            Log = log;
        }

        public int Evaluate(BossEffectValue value)
        {
            int playerCount = Players?.Count ?? 0;
            int missingHP = Mathf.Max(0, Boss.MaxHP - Boss.CurrentHP);
            return value.Evaluate(Round, playerCount, missingHP);
        }
    }
}