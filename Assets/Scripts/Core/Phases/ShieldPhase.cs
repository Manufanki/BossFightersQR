// Phase 2: the players look at the shields, which were refilled together with the new attack plan.
public sealed class ShieldPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Shield;
    public ShieldPhase(string instructionText) : base(instructionText) { }
}
