using System.Collections.Generic;

public enum CardEffectResolutionOutcome
{
    Applied,
    NoOp,
    Rejected
}

public static class CardEffectCategories
{
    public const string Attack = "attack";
    public const string Support = "support";
    public const string Protection = "protection";
    public const string Utility = "utility";
}

public static class CardEffectTypeIds
{
    public const string Attack = "attack";
    public const string AttackBoost = "attack_boost";
    public const string ShieldStrike = "shield_strike";
    public const string Support = "support";
    public const string Protection = "protection";
    public const string Lightning = "lightning";
    public const string Heal = "heal";
    public const string Draw = "draw";
    public const string RemoveStatus = "remove_status";
    public const string ExtraTurn = "extra_turn";
    public const string CleanseAttack = "cleanse_attack";
    public const string Special = "special";
}

public sealed class CardEffectResolutionContext
{
    public string EffectType { get; set; }
    public string Category { get; set; }
    public Player SourcePlayer { get; set; }
    public IReadOnlyList<Player> SelectedTargets { get; set; } = new List<Player>();
    public int? Amount { get; set; }
    public DamageType? DamageType { get; set; }
    public StatusEffectType? StatusType { get; set; }
    public DamageType? ShieldType { get; set; }
    public string TargetMode { get; set; }
    public CardEffectResolutionOutcome Outcome { get; set; }
}

public sealed class BossRuleEventContext
{
    public string EventType { get; private set; }
    public BossController Boss { get; private set; }
    public int Round { get; private set; }
    public GamePhase? Phase { get; private set; }
    public DamageType? ShieldType { get; private set; }
    public CardEffectResolutionContext CardEffect { get; private set; }
    public Player CurrentPlayer { get; private set; }

    public static BossRuleEventContext ForPhase(BossController boss, GamePhase phase, int round, Player currentPlayer = null)
    {
        return new BossRuleEventContext
        {
            EventType = BossRuleEventTypes.PhaseEntered,
            Boss = boss,
            Phase = phase,
            Round = round,
            CurrentPlayer = currentPlayer
        };
    }

    public static BossRuleEventContext ForShieldBroken(BossController boss, DamageType shieldType, GamePhase? phase, int round, Player currentPlayer = null)
    {
        return new BossRuleEventContext
        {
            EventType = BossRuleEventTypes.ShieldBroken,
            Boss = boss,
            ShieldType = shieldType,
            Phase = phase,
            Round = round,
            CurrentPlayer = currentPlayer
        };
    }

    public static BossRuleEventContext ForCardEffect(BossController boss, CardEffectResolutionContext cardEffect, GamePhase? phase, int round, Player currentPlayer = null)
    {
        return new BossRuleEventContext
        {
            EventType = BossRuleEventTypes.CardEffectResolved,
            Boss = boss,
            CardEffect = cardEffect,
            Phase = phase,
            Round = round,
            CurrentPlayer = currentPlayer
        };
    }
}