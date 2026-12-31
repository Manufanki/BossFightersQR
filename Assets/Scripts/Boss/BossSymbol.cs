// The symbols of the rule card "Boss-Symbole", shown on every message they belong to.
public enum BossSymbol
{
    None,
    // An attack of the boss.
    Attack,
    // An ability that waits for a certain health of the boss.
    Health,
    // The boss reacts to what the heroes do.
    Reaction,
    // An ability that comes back regularly, or whose time has run out.
    Time,
    // The effect of a boss shield.
    Shield
}
