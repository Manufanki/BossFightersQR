using System;

public sealed class BossConditionEvaluator
{
    public bool Evaluate(BossConditionDefinition condition, BossRuleEventContext context)
    {
        if (condition == null || context == null)
            return false;

        switch (condition.type)
        {
            case BossConditionTypes.All:
                if (condition.children == null)
                    return true;
                foreach (BossConditionDefinition child in condition.children)
                {
                    if (!Evaluate(child, context))
                        return false;
                }
                return true;
            case BossConditionTypes.Any:
                if (condition.children == null)
                    return false;
                foreach (BossConditionDefinition child in condition.children)
                {
                    if (Evaluate(child, context))
                        return true;
                }
                return false;
            case BossConditionTypes.Not:
                return condition.children != null && condition.children.Count == 1
                    && !Evaluate(condition.children[0], context);
            case BossConditionTypes.Compare:
                return EvaluateComparison(condition, context);
            default:
                return false;
        }
    }

    private static bool EvaluateComparison(BossConditionDefinition condition, BossRuleEventContext context)
    {
        if (TryGetInteger(condition.field, context, out int actualInteger))
            return Compare(actualInteger, condition.intValue, condition.comparison);
        if (TryGetString(condition.field, context, out string actualString))
            return Compare(actualString, condition.stringValue, condition.comparison);
        return false;
    }

    private static bool TryGetInteger(string field, BossRuleEventContext context, out int value)
    {
        value = 0;
        switch (field)
        {
            case BossConditionFields.Round:
                value = context.Round;
                return true;
            case BossConditionFields.BossHP when context.Boss != null:
                value = context.Boss.CurrentHP;
                return true;
            case BossConditionFields.BossMissingHP when context.Boss != null:
                value = Math.Max(0, context.Boss.MaxHP - context.Boss.CurrentHP);
                return true;
            case BossConditionFields.CardAmount when context.CardEffect?.Amount != null:
                value = context.CardEffect.Amount.Value;
                return true;
            default:
                return false;
        }
    }

    private static bool TryGetString(string field, BossRuleEventContext context, out string value)
    {
        value = null;
        switch (field)
        {
            case BossConditionFields.Phase when context.Phase.HasValue:
                value = context.Phase.Value.ToString();
                return true;
            case BossConditionFields.RoundParity:
                value = context.Round % 2 == 0 ? "even" : "odd";
                return true;
            case BossConditionFields.ShieldType when context.ShieldType.HasValue:
                value = context.ShieldType.Value.ToString();
                return true;
            case BossConditionFields.CardEffectType when context.CardEffect != null && !string.IsNullOrEmpty(context.CardEffect.EffectType):
                value = context.CardEffect.EffectType;
                return true;
            case BossConditionFields.CardEffectCategory when context.CardEffect != null && !string.IsNullOrEmpty(context.CardEffect.Category):
                value = context.CardEffect.Category;
                return true;
            case BossConditionFields.CardEffectOutcome when context.CardEffect != null:
                value = context.CardEffect.Outcome.ToString();
                return true;
            case BossConditionFields.CardDamageType when context.CardEffect?.DamageType != null:
                value = context.CardEffect.DamageType.Value.ToString();
                return true;
            case BossConditionFields.CardStatusType when context.CardEffect?.StatusType != null:
                value = context.CardEffect.StatusType.Value.ToString();
                return true;
            case BossConditionFields.CardTargetMode when context.CardEffect != null && !string.IsNullOrEmpty(context.CardEffect.TargetMode):
                value = context.CardEffect.TargetMode;
                return true;
            case BossConditionFields.SourcePlayer when context.CardEffect?.SourcePlayer != null:
                value = context.CurrentPlayer == context.CardEffect.SourcePlayer
                    ? "active"
                    : $"player:{context.CardEffect.SourcePlayer.PlayerNumber}";
                return true;
            case BossConditionFields.ShieldType when context.CardEffect?.ShieldType != null:
                value = context.CardEffect.ShieldType.Value.ToString();
                return true;
            default:
                return false;
        }
    }

    private static bool Compare(int actual, int expected, string comparison)
    {
        switch (comparison)
        {
            case BossComparisonOperators.Equal: return actual == expected;
            case BossComparisonOperators.NotEqual: return actual != expected;
            case BossComparisonOperators.GreaterThan: return actual > expected;
            case BossComparisonOperators.GreaterThanOrEqual: return actual >= expected;
            case BossComparisonOperators.LessThan: return actual < expected;
            case BossComparisonOperators.LessThanOrEqual: return actual <= expected;
            default: return false;
        }
    }

    private static bool Compare(string actual, string expected, string comparison)
    {
        bool equal = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        return comparison == BossComparisonOperators.Equal
            ? equal
            : comparison == BossComparisonOperators.NotEqual && !equal;
    }
}