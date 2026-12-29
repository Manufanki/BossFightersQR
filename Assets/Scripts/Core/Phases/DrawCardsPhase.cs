using System.Linq;

// Phase 7: players draw back up to their hand limit.
public sealed class DrawCardsPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.DrawCards;
    public DrawCardsPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        HeroTracker heroes = session.Heroes;
        Player[] limited = heroes.Players.Where(player => player.HandLimitReduction > 0).ToArray();
        if (heroes.IsAutomatic && limited.Length > 0)
            session.Enqueue(new MessagePopupStep("Handkartenlimit", string.Join("\n", limited.Select(player =>
                $"{player.DisplayName}: Dein Handkartenlimit ist um {player.HandLimitReduction} kleiner."))));

        base.Execute(session);
    }
}
