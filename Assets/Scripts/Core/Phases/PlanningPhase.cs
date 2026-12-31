// Phase 1: the boss refills its shields and picks its attacks for the round.
public sealed class PlanningPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Planning;
    public PlanningPhase(string instructionText) : base(instructionText) { }

    // The players draw their first hand before round 1.
    protected override string Describe(GameSession session, string instructionText) =>
        session.Round == 1 ? GameText.AddHandLimits(instructionText, session.Heroes.Players) : instructionText;

    protected override bool IsPopupNecessary(GameSession session) => session.Round == 1;

    public override void Execute(GameSession session)
    {
        // Before the triggers, which may strengthen the new shields.
        session.Boss.ResetShields(session.Round);
        session.EnrageBoss();
        // Triggers apply first, so planned attacks include any updated bonus.
        session.RaisePhaseTriggers(PhaseId);
        session.Enqueue(new ActionStep(() =>
        {
            session.Boss.PlanAttacks();
            session.SetPlanVisible(true);
        }));
    }
}
