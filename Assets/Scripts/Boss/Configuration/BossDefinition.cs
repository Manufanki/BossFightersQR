using System;
using System.Collections.Generic;

[Serializable]
public class BossDefinition
{
    public const int CurrentSchemaVersion = 1;

    public int schemaVersion = CurrentSchemaVersion;
    public string id = Guid.NewGuid().ToString("N");
    public string displayName = "New Boss";
    public int maxHP = 50;
    public BossShieldSet initialShields;
    public BossImageDefinition image = new BossImageDefinition();
    public List<BossAttack> attacks = new List<BossAttack>();
    public List<BossRuleDefinition> rules = new List<BossRuleDefinition>();
}

[Serializable]
public class BossImageDefinition
{
    public string relativePath;
    public string contentType;
    public int width;
    public int height;
}

[Serializable]
public class BossRuleDefinition
{
    public string id = Guid.NewGuid().ToString("N");
    public string name = "New Rule";
    public string eventType = BossRuleEventTypes.PhaseEntered;
    public BossRuleRepeatPolicy repeatPolicy = BossRuleRepeatPolicy.EveryMatch;
    public string popupText;
    public BossConditionDefinition condition = BossConditionDefinition.MatchAll();
    public List<BossEffectDefinition> effects = new List<BossEffectDefinition>();
}

public enum BossRuleRepeatPolicy
{
    EveryMatch,
    OncePerPhase,
    OncePerRound,
    OncePerFight
}

public static class BossRuleEventTypes
{
    public const string PhaseEntered = "phase.entered";
    public const string ShieldBroken = "boss.shield_broken";
    public const string CardEffectResolved = "card.effect_resolved";
}

[Serializable]
public class BossConditionDefinition
{
    public string type = BossConditionTypes.All;
    public List<BossConditionDefinition> children = new List<BossConditionDefinition>();
    public string field;
    public string comparison = BossComparisonOperators.Equal;
    public string stringValue;
    public int intValue;

    public static BossConditionDefinition MatchAll() => new BossConditionDefinition();
}

public static class BossConditionTypes
{
    public const string All = "all";
    public const string Any = "any";
    public const string Not = "not";
    public const string Compare = "compare";
}

public static class BossComparisonOperators
{
    public const string Equal = "equal";
    public const string NotEqual = "not_equal";
    public const string GreaterThan = "greater_than";
    public const string GreaterThanOrEqual = "greater_than_or_equal";
    public const string LessThan = "less_than";
    public const string LessThanOrEqual = "less_than_or_equal";
}

public static class BossConditionFields
{
    public const string Phase = "phase";
    public const string Round = "round";
    public const string RoundParity = "round.parity";
    public const string BossHP = "boss.hp";
    public const string BossMissingHP = "boss.missing_hp";
    public const string ShieldType = "shield.type";
    public const string CardEffectType = "card.effect_type";
    public const string CardEffectCategory = "card.category";
    public const string CardEffectOutcome = "card.outcome";
    public const string CardAmount = "card.amount";
    public const string CardDamageType = "card.damage_type";
    public const string CardStatusType = "card.status_type";
    public const string CardTargetMode = "card.target_mode";
    public const string SourcePlayer = "card.source_player";
}

[Serializable]
public class BossEffectDefinition
{
    public string type = BossEffectTypes.Heal;
    public BossTargetMode targetMode = BossTargetMode.AllPlayers;
    public BossEffectValue value;
    public DamageType damageType = DamageType.Melee;
    public StatusEffectType statusType;
}

public static class BossEffectTypes
{
    public const string AttackUp = "attack.modify";
    public const string DamagePlayers = "players.damage";
    public const string StatusPlayers = "players.status";
    public const string ShieldUp = "boss.shield.modify";
    public const string Poison = "boss.poison.modify";
    public const string Heal = "boss.heal";
    public const string DamageBoss = "boss.damage";
}
