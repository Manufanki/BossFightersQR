using System;
using System.Collections.Generic;

public class BossAbilitySystem
{
    private readonly BossController _boss;
    private readonly IReadOnlyList<Player> _players;
    private readonly Func<Player> _getCurrentPlayer;
    private readonly Action<BossRuleDefinition> _onRuleDue;
    private readonly BossConditionEvaluator _conditionEvaluator = new BossConditionEvaluator();
    private readonly BossRuleRegistry _registry = new BossRuleRegistry();
    private readonly HashSet<string> _firedFightRules = new HashSet<string>();
    private readonly HashSet<string> _firedRoundRules = new HashSet<string>();
    private readonly HashSet<string> _firedPhaseRules = new HashSet<string>();
    private GamePhase? _currentPhase;
    private int _currentRound;

    public BossAbilitySystem(BossController boss, IReadOnlyList<Player> players, Func<Player> getCurrentPlayer, Action<BossRuleDefinition> onRuleDue)
    {
        _boss = boss;
        _players = players;
        _getCurrentPlayer = getCurrentPlayer;
        _onRuleDue = onRuleDue;
        _boss.OnShieldDestroyed += HandleShieldDestroyed;
    }

    public void ResetRound()
    {
    }

    public void EvaluatePhaseEntry(GamePhase phase, int round)
    {
        _currentPhase = phase;
        _currentRound = round;
        Evaluate(BossRuleEventContext.ForPhase(_boss, phase, round, _getCurrentPlayer?.Invoke()));
    }

    public void HandleCardEffectResolved(CardEffectResolutionContext cardEffect)
    {
        Evaluate(BossRuleEventContext.ForCardEffect(
            _boss, cardEffect, _currentPhase, _currentRound, _getCurrentPlayer?.Invoke()));
    }

    public void ApplyEffects(BossRuleDefinition rule, int round, Action<string> log)
    {
        if (rule?.effects == null)
            return;

        var context = new BossRuleRegistry.ExecutionContext(_boss, _players, _getCurrentPlayer, round, log);
        foreach (BossEffectDefinition effect in rule.effects)
            _registry.Execute(effect, context);
    }

    public string DescribeRule(BossRuleDefinition rule) => _registry.DescribeRule(rule);

    private void HandleShieldDestroyed(DamageType shieldType)
    {
        Evaluate(BossRuleEventContext.ForShieldBroken(
            _boss, shieldType, _currentPhase, _currentRound, _getCurrentPlayer?.Invoke()));
    }

    private void Evaluate(BossRuleEventContext context)
    {
        if (_boss.Definition?.rules == null)
            return;

        foreach (BossRuleDefinition rule in _boss.Definition.rules)
        {
            if (rule == null
                || !string.Equals(rule.eventType, context.EventType, StringComparison.Ordinal)
                || !_conditionEvaluator.Evaluate(rule.condition, context)
                || HasFired(rule))
                continue;

            MarkFired(rule);
            _onRuleDue?.Invoke(rule);
        }
    }

    private bool HasFired(BossRuleDefinition rule)
    {
        string id = rule.id ?? string.Empty;
        switch (rule.repeatPolicy)
        {
            case BossRuleRepeatPolicy.OncePerFight: return _firedFightRules.Contains(id);
            case BossRuleRepeatPolicy.OncePerRound: return _firedRoundRules.Contains(RoundKey(id));
            case BossRuleRepeatPolicy.OncePerPhase: return _firedPhaseRules.Contains(PhaseKey(id));
            default: return false;
        }
    }

    private void MarkFired(BossRuleDefinition rule)
    {
        string id = rule.id ?? string.Empty;
        switch (rule.repeatPolicy)
        {
            case BossRuleRepeatPolicy.OncePerFight:
                _firedFightRules.Add(id);
                break;
            case BossRuleRepeatPolicy.OncePerRound:
                _firedRoundRules.Add(RoundKey(id));
                break;
            case BossRuleRepeatPolicy.OncePerPhase:
                _firedPhaseRules.Add(PhaseKey(id));
                break;
        }
    }

    private string RoundKey(string ruleId) => $"{ruleId}:{_currentRound}";

    private string PhaseKey(string ruleId) => $"{ruleId}:{_currentRound}:{_currentPhase}";
}
