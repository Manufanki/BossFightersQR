// Shared behaviour for phases that show an instruction popup, act once it is acknowledged,
// and end when everything they caused is resolved.
public abstract class PopupPhase : IGamePhase
{
    private readonly string _instructionText;

    public abstract GamePhase PhaseId { get; }
    public bool IsComplete { get; private set; }

    protected PopupPhase(string instructionText)
    {
        _instructionText = instructionText;
    }

    public void Enter(GameSession session)
    {
        IsComplete = false;
        session.Log($"Entering phase: {PhaseId}");
        session.ShowPhasePopup(PhaseId, Describe(session, _instructionText));
    }

    protected virtual string Describe(GameSession session, string instructionText) => instructionText;

    // Phases without rules of their own only fire the boss triggers of the phase.
    public virtual void Execute(GameSession session) => session.RaisePhaseTriggers(PhaseId);

    public void OnIdle() => IsComplete = true;
}
