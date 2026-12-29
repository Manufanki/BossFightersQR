// Phase 5: status effects such as poison take effect.
public sealed class StatusPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Status;
    public StatusPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        int poison = session.Boss.PoisonTokens;
        if (poison > 0)
            session.Enqueue(new MessagePopupStep("Poison Damage", $"Boss takes {poison} damage from poison.", session.Boss.TickPoison));

        session.RaisePhaseTriggers(PhaseId);
    }
}
