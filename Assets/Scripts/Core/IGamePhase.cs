// A single step of the 7-phase round loop, driven by PhaseStateMachine.
public interface IGamePhase
{
    GamePhase PhaseId { get; }
    bool IsComplete { get; }

    // The phase starts: show its instructions to the players.
    void Enter(GameSession session);

    // The players acknowledged the instructions: do what the phase is about.
    void Execute(GameSession session);

    // Every popup and selection of the phase is resolved.
    void OnIdle();
}
