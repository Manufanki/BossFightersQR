// Phase 1: the boss picks its attacks for the round.
public sealed class PlanningPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Planning;
    public PlanningPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        // Triggers apply first, so planned attacks include any updated bonus.
        session.RaisePhaseTriggers(PhaseId);
        session.Enqueue(new ActionStep(session.Boss.PlanAttacks));
    }
}
