using System.Collections.Generic;
using System.Linq;

// Phase 7: players draw back up to their hand limit.
public sealed class DrawCardsPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.DrawCards;
    private readonly string _statusInstruction;
    private readonly string _dropInstruction;

    public DrawCardsPhase(string instructionText, string statusInstruction, string dropInstruction) : base(instructionText)
    {
        _statusInstruction = statusInstruction;
        _dropInstruction = dropInstruction;
    }

    protected override bool NeedsPlayers(GameSession session) => session.HasPrintedCards;

    // The only pause at the end of a round, so it also reminds of phases 5 and 6 if they were left out.
    protected override bool IsPopupNecessary(GameSession session) => true;

    protected override string Describe(GameSession session, string instructionText) =>
        GameText.AddHandLimits(session.OnlyNecessaryMessages ? DescribeEndOfRound(session, instructionText) : instructionText,
            session.Heroes.Players.Where(player => !session.UsesVirtualCards(player)));

    private string DescribeEndOfRound(GameSession session, string instructionText)
    {
        var steps = new List<string> { _dropInstruction, instructionText };
        // The players take the damage of their own poison unless the app does it.
        if (!session.Heroes.IsAutomatic)
            steps.Insert(0, _statusInstruction);
        return string.Join(" ", steps);
    }

    public override void Execute(GameSession session)
    {
        HeroTracker heroes = session.Heroes;
        Player[] limited = heroes.Players.Where(player => !player.HasKnownCards && player.HandLimitReduction > 0).ToArray();
        if (heroes.IsAutomatic && limited.Length > 0)
            session.Enqueue(new MessagePopupStep(Texts.Get("Handkartenlimit"), string.Join("\n", limited.Select(player =>
                Texts.Format($"{player.DisplayName}: Dein Handkartenlimit ist um {player.HandLimitReduction} kleiner.")))));

        session.Table?.DrawUp();
        base.Execute(session);
    }
}
