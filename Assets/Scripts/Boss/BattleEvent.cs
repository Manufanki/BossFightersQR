// Something that happened in the fight and may fire boss triggers. To let bosses react to
// something new, add a subclass, raise it in GameSession or BossController, and add a trigger.
public abstract class BattleEvent
{
    // The hero who caused it. Without one, the active hero counts.
    public Player Hero { get; set; }
}

public sealed class PhaseEnteredEvent : BattleEvent
{
    public GamePhase Phase { get; }
    public PhaseEnteredEvent(GamePhase phase) => Phase = phase;
}

public sealed class BossHitEvent : BattleEvent
{
    public int Damage { get; }
    public DamageType Type { get; }

    public BossHitEvent(int damage, DamageType type = DamageType.None)
    {
        Damage = damage;
        Type = type;
    }
}

public sealed class BossHealthChangedEvent : BattleEvent { }

// The boss has no health left. The fight goes on if an ability gives it new health.
public sealed class BossDefeatedEvent : BattleEvent { }

public sealed class ShieldBrokenEvent : BattleEvent
{
    public ShieldType Shield { get; }
    public ShieldMark Mark { get; }

    public ShieldBrokenEvent(ShieldType shield, ShieldMark mark = ShieldMark.None)
    {
        Shield = shield;
        Mark = mark;
    }
}

// A card or an item took effect completely.
public sealed class CardPlayedEvent : BattleEvent
{
    public CardData Card { get; }
    public CardPlayedEvent(CardData card) => Card = card;
}

// A planned attack cost the hero health.
public sealed class HeroHurtEvent : BattleEvent { }

public sealed class FormEnteredEvent : BattleEvent
{
    public string Form { get; }
    public FormEnteredEvent(string form) => Form = form;
}

public sealed class PartHitEvent : BattleEvent
{
    public string Part { get; }
    public PartHitEvent(string part) => Part = part;
}

public sealed class PartDefeatedEvent : BattleEvent
{
    public string Part { get; }
    public PartDefeatedEvent(string part) => Part = part;
}

public sealed class VariableChangedEvent : BattleEvent
{
    public string Variable { get; }
    public decimal Before { get; }
    public decimal Now { get; }

    public VariableChangedEvent(string variable, decimal before, decimal now)
    {
        Variable = variable;
        Before = before;
        Now = now;
    }
}

// The parts of the fight a trigger condition may look at.
public readonly struct BattleState
{
    public int Round { get; }
    public int BossHP { get; }
    public int BossMaxHP { get; }

    public BattleState(int round, int bossHP, int bossMaxHP = 0)
    {
        Round = round;
        BossHP = bossHP;
        BossMaxHP = bossMaxHP;
    }
}
