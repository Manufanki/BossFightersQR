using System;
using System.Collections.Generic;

public static class BossDefinitionValidator
{
    private static readonly HashSet<string> EventTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        BossRuleEventTypes.PhaseEntered,
        BossRuleEventTypes.ShieldBroken,
        BossRuleEventTypes.CardEffectResolved
    };

    private static readonly HashSet<string> EffectTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        BossEffectTypes.AttackUp,
        BossEffectTypes.DamagePlayers,
        BossEffectTypes.StatusPlayers,
        BossEffectTypes.ShieldUp,
        BossEffectTypes.Poison,
        BossEffectTypes.Heal,
        BossEffectTypes.DamageBoss
    };
    private static readonly HashSet<string> NumericFields = new HashSet<string>(StringComparer.Ordinal)
    {
        BossConditionFields.Round, BossConditionFields.BossHP,
        BossConditionFields.BossMissingHP, BossConditionFields.CardAmount
    };
    private static readonly HashSet<string> StringFields = new HashSet<string>(StringComparer.Ordinal)
    {
        BossConditionFields.Phase, BossConditionFields.RoundParity, BossConditionFields.ShieldType,
        BossConditionFields.CardEffectType, BossConditionFields.CardEffectCategory,
        BossConditionFields.CardEffectOutcome, BossConditionFields.CardDamageType,
        BossConditionFields.CardStatusType, BossConditionFields.CardTargetMode,
        BossConditionFields.SourcePlayer
    };

    public static List<string> Validate(BossDefinition definition)
    {
        var errors = new List<string>();
        if (definition == null)
        {
            errors.Add("Boss definition is missing.");
            return errors;
        }

        if (string.IsNullOrWhiteSpace(definition.id))
            errors.Add("Boss ID is required.");
        if (string.IsNullOrWhiteSpace(definition.displayName))
            errors.Add("Boss name is required.");
        if (definition.maxHP <= 0)
            errors.Add("Maximum HP must be greater than zero.");
        if (definition.initialShields.melee < 0 || definition.initialShields.ranged < 0 || definition.initialShields.magic < 0)
            errors.Add("Starting shields cannot be negative.");

        for (int index = 0; index < (definition.attacks?.Count ?? 0); index++)
        {
            BossAttack attack = definition.attacks[index];
            if (attack == null)
                errors.Add($"Attack {index + 1} is empty.");
            else if (attack.minDamage < 0 || attack.maxDamage < attack.minDamage)
                errors.Add($"Attack {index + 1} has an invalid damage range.");
        }

        var ruleIds = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < (definition.rules?.Count ?? 0); index++)
        {
            BossRuleDefinition rule = definition.rules[index];
            ValidateRule(rule, index, errors);
            if (rule != null && !string.IsNullOrWhiteSpace(rule.id) && !ruleIds.Add(rule.id))
                errors.Add($"Rule {index + 1} duplicates stable ID '{rule.id}'.");
        }

        return errors;
    }

    private static void ValidateRule(BossRuleDefinition rule, int index, List<string> errors)
    {
        string path = $"Rule {index + 1}";
        if (rule == null)
        {
            errors.Add($"{path} is empty.");
            return;
        }
        if (string.IsNullOrWhiteSpace(rule.id))
            errors.Add($"{path} needs a stable ID.");
        if (!EventTypes.Contains(rule.eventType ?? string.Empty))
            errors.Add($"{path} uses unsupported event type '{rule.eventType}'.");
        ValidateCondition(rule.condition, rule.eventType, path, errors, 0);

        for (int effectIndex = 0; effectIndex < (rule.effects?.Count ?? 0); effectIndex++)
        {
            BossEffectDefinition effect = rule.effects[effectIndex];
            if (effect == null || !EffectTypes.Contains(effect.type ?? string.Empty))
                errors.Add($"{path}, effect {effectIndex + 1} has an unsupported type.");
        }
    }

    private static void ValidateCondition(BossConditionDefinition condition, string eventType, string path, List<string> errors, int depth)
    {
        if (depth > 12)
        {
            errors.Add($"{path} condition nesting exceeds 12 levels.");
            return;
        }
        if (condition == null)
        {
            errors.Add($"{path} has no condition.");
            return;
        }

        switch (condition.type)
        {
            case BossConditionTypes.All:
            case BossConditionTypes.Any:
                foreach (BossConditionDefinition child in condition.children ?? new List<BossConditionDefinition>())
                    ValidateCondition(child, eventType, path, errors, depth + 1);
                break;
            case BossConditionTypes.Not:
                if (condition.children == null || condition.children.Count != 1)
                    errors.Add($"{path} NOT condition must contain exactly one child.");
                else
                    ValidateCondition(condition.children[0], eventType, path, errors, depth + 1);
                break;
            case BossConditionTypes.Compare:
                if (string.IsNullOrWhiteSpace(condition.field))
                    errors.Add($"{path} comparison field is required.");
                else if (!NumericFields.Contains(condition.field) && !StringFields.Contains(condition.field))
                    errors.Add($"{path} uses unsupported field '{condition.field}'.");
                else if (!IsFieldAvailable(condition.field, eventType))
                    errors.Add($"{path} field '{condition.field}' is unavailable for event '{eventType}'.");
                else if (StringFields.Contains(condition.field)
                    && condition.comparison != BossComparisonOperators.Equal
                    && condition.comparison != BossComparisonOperators.NotEqual)
                    errors.Add($"{path} string field '{condition.field}' only supports equality comparisons.");
                break;
            default:
                errors.Add($"{path} uses unsupported condition type '{condition.type}'.");
                break;
        }
    }

    private static bool IsFieldAvailable(string field, string eventType)
    {
        if (field == BossConditionFields.Phase || field == BossConditionFields.Round
            || field == BossConditionFields.RoundParity || field == BossConditionFields.BossHP
            || field == BossConditionFields.BossMissingHP)
            return true;
        if (field == BossConditionFields.ShieldType)
            return eventType == BossRuleEventTypes.ShieldBroken || eventType == BossRuleEventTypes.CardEffectResolved;
        return eventType == BossRuleEventTypes.CardEffectResolved;
    }
}