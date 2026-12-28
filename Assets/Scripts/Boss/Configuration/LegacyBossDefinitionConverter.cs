using System.Collections.Generic;

public static class LegacyBossDefinitionConverter
{
    public static BossDefinition Convert(BossData data)
    {
        if (data == null)
            return null;

        var definition = new BossDefinition
        {
            id = "legacy",
            displayName = data.bossName,
            maxHP = data.maxHP,
            initialShields = data.initialShields,
            attacks = data.attacks != null ? new List<BossAttack>(data.attacks) : new List<BossAttack>(),
            rules = new List<BossRuleDefinition>()
        };

        if (data.modularTriggers == null)
            return definition;
        for (int index = 0; index < data.modularTriggers.Count; index++)
        {
            BossRuleDefinition rule = ConvertTrigger(data.modularTriggers[index], index);
            if (rule != null)
                definition.rules.Add(rule);
        }
        return definition;
    }

    private static BossRuleDefinition ConvertTrigger(BossTrigger trigger, int index)
    {
        if (trigger == null)
            return null;

        var rule = new BossRuleDefinition
        {
            id = $"legacy-rule-{index}",
            name = trigger.triggerName,
            popupText = trigger.popupText,
            condition = BossConditionDefinition.MatchAll(),
            effects = ConvertEffects(trigger.effects)
        };

        switch (trigger)
        {
            case BossRoundTrigger round:
                rule.eventType = BossRuleEventTypes.PhaseEntered;
                rule.repeatPolicy = round.oneShot ? BossRuleRepeatPolicy.OncePerFight : BossRuleRepeatPolicy.OncePerPhase;
                rule.condition.children.Add(CompareString(BossConditionFields.Phase, round.phase.ToString()));
                rule.condition.children.Add(CompareInt(BossConditionFields.Round, BossComparisonOperators.GreaterThanOrEqual, round.fromRound));
                if (round.timing == BossTriggerTiming.EvenRounds)
                    rule.condition.children.Add(CompareString(BossConditionFields.RoundParity, "even"));
                else if (round.timing == BossTriggerTiming.OddRounds)
                    rule.condition.children.Add(CompareString(BossConditionFields.RoundParity, "odd"));
                else if (round.timing == BossTriggerTiming.SpecificRound)
                    rule.condition.children.Add(CompareInt(BossConditionFields.Round, BossComparisonOperators.Equal, round.specificRound));
                return rule;
            case BossHealthTrigger health:
                rule.eventType = BossRuleEventTypes.PhaseEntered;
                rule.repeatPolicy = BossRuleRepeatPolicy.OncePerFight;
                rule.condition.children.Add(CompareString(BossConditionFields.Phase, health.phase.ToString()));
                rule.condition.children.Add(CompareInt(BossConditionFields.BossHP, BossComparisonOperators.LessThanOrEqual, health.hpAtOrBelow));
                return rule;
            case BossShieldBrokenTrigger shield:
                rule.eventType = BossRuleEventTypes.ShieldBroken;
                rule.repeatPolicy = BossRuleRepeatPolicy.OncePerRound;
                rule.condition.children.Add(CompareString(BossConditionFields.ShieldType, shield.shieldType.ToString()));
                return rule;
            case BossHitReactionTrigger hit:
                rule.eventType = BossRuleEventTypes.CardEffectResolved;
                rule.repeatPolicy = hit.oneShot ? BossRuleRepeatPolicy.OncePerFight : BossRuleRepeatPolicy.EveryMatch;
                rule.condition.children.Add(CompareString(BossConditionFields.CardEffectCategory, CardEffectCategories.Attack));
                rule.condition.children.Add(CompareInt(BossConditionFields.CardAmount, BossComparisonOperators.GreaterThanOrEqual, hit.hitThreshold));
                return rule;
            default:
                return null;
        }
    }

    private static List<BossEffectDefinition> ConvertEffects(List<BossEffect> effects)
    {
        var converted = new List<BossEffectDefinition>();
        if (effects == null)
            return converted;
        foreach (BossEffect effect in effects)
        {
            BossEffectDefinition definition = ConvertEffect(effect);
            if (definition != null)
                converted.Add(definition);
        }
        return converted;
    }

    private static BossEffectDefinition ConvertEffect(BossEffect effect)
    {
        switch (effect)
        {
            case BossAttackUpEffect attack:
                return NewEffect(BossEffectTypes.AttackUp, attack.amount, attack.targetMode);
            case BossDamagePlayersEffect damage:
                return NewEffect(BossEffectTypes.DamagePlayers, damage.damage, damage.targetMode);
            case BossStatusPlayersEffect status:
                BossEffectDefinition statusDefinition = NewEffect(BossEffectTypes.StatusPlayers, status.tokens, status.targetMode);
                statusDefinition.statusType = status.statusEffect;
                return statusDefinition;
            case BossShieldUpEffect shield:
                BossEffectDefinition shieldDefinition = NewEffect(BossEffectTypes.ShieldUp, shield.amount, BossTargetMode.AllPlayers);
                shieldDefinition.damageType = shield.shieldType;
                return shieldDefinition;
            case BossPoisonEffect poison:
                return NewEffect(BossEffectTypes.Poison, poison.tokens, BossTargetMode.AllPlayers);
            case BossHealEffect heal:
                return NewEffect(BossEffectTypes.Heal, heal.amount, BossTargetMode.AllPlayers);
            default:
                return null;
        }
    }

    private static BossEffectDefinition NewEffect(string type, BossEffectValue value, BossTargetMode targetMode)
    {
        return new BossEffectDefinition { type = type, value = value, targetMode = targetMode };
    }

    private static BossConditionDefinition CompareInt(string field, string comparison, int value)
    {
        return new BossConditionDefinition { type = BossConditionTypes.Compare, field = field, comparison = comparison, intValue = value };
    }

    private static BossConditionDefinition CompareString(string field, string value)
    {
        return new BossConditionDefinition { type = BossConditionTypes.Compare, field = field, comparison = BossComparisonOperators.Equal, stringValue = value };
    }
}