// Phase 5: status effects such as poison take effect.
public sealed class StatusPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Status;
    public StatusPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        int poison = session.Boss.PoisonTokens;
        if (poison > 0)
            session.Enqueue(new MessagePopupStep("Gift", $"Der Boss erleidet {poison} Schaden durch Gift.", session.Boss.TickPoison));

        HeroTracker heroes = session.Heroes;
        if (heroes.IsAutomatic && heroes.HasPoisonedHeroes)
            session.Enqueue(new MessagePopupStep("Gift", heroes.DescribePoison, heroes.TickPoison));

        session.RaisePhaseTriggers(PhaseId);
    }
}
