// A single step of the 7-phase round loop, driven by PhaseStateMachine.
public interface IGamePhase
{
    GamePhase PhaseId { get; }
    bool IsComplete { get; }

    void Enter(GameSession session);
    void Tick(GameSession session);
    void Exit(GameSession session);
}
