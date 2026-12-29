// Something that happened in the fight and may fire boss triggers.
public abstract class BattleEvent
{
}

public sealed class PhaseEnteredEvent : BattleEvent
{
    public GamePhase Phase { get; }
    public PhaseEnteredEvent(GamePhase phase) => Phase = phase;
}

public sealed class BossHitEvent : BattleEvent
{
    public int Damage { get; }
    public BossHitEvent(int damage) => Damage = damage;
}

public sealed class ShieldBrokenEvent : BattleEvent
{
    public ShieldType Shield { get; }
    public ShieldBrokenEvent(ShieldType shield) => Shield = shield;
}

// The parts of the fight a trigger condition may look at.
public readonly struct BattleState
{
    public int Round { get; }
    public int BossHP { get; }

    public BattleState(int round, int bossHP)
    {
        Round = round;
        BossHP = bossHP;
    }
}
