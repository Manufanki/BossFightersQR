// Shared behaviour for phases that wait for the player to acknowledge their instruction popup.
public abstract class PopupPhase : IGamePhase
{
    private readonly string _instructionText;

    public abstract GamePhase PhaseId { get; }
    public bool IsComplete { get; private set; }

    protected PopupPhase(string instructionText)
    {
        _instructionText = instructionText;
    }

    public virtual void Enter(GameSession session)
    {
        IsComplete = false;
        session.Log($"Entering phase: {PhaseId}");
        session.ShowPhasePopup(PhaseId, _instructionText);
    }

    public virtual void Tick(GameSession session)
    {
    }

    public virtual void Exit(GameSession session)
    {
    }

    public void Complete()
    {
        IsComplete = true;
    }
}
