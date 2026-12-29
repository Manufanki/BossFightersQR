// Phase 2: the boss shields refill to their configured values.
public sealed class ShieldPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Shield;
    public ShieldPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        session.Enqueue(new ActionStep(session.Boss.ResetShields));
        session.RaisePhaseTriggers(PhaseId);
    }
}
