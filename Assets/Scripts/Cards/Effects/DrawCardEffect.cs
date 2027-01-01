using System;

// Lets a player draw cards from their draw pile, or to put hand cards back on
// it if the value is negative.
[Serializable]
public class DrawCardEffect : CardEffect
{
    public EffectValue cardsToDraw;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        int count = context.Evaluate(cardsToDraw);
        if (context.Heroes.CardTable is { LetsPlayersChoose: true } table)
        {
            targetMode.Affect(context, count < 0
                    ? Texts.Format($"{GameText.GetCards(-count)} aus der Hand auf den Nachziehstapel legen")
                    : Texts.Format($"{GameText.GetCards(count)} ziehen"),
                Question.None, player => table.DrawByCard(player, player, TargetMode.PreviousTarget, count));
            return;
        }

        // Physical draw piles are handled by the players; the app only reports the instruction.
        context.Report(count < 0
            ? Texts.Format($"{targetMode.Describe(context)}: {GameText.GetCards(-count)} aus der Hand auf den Nachziehstapel legen.")
            : Texts.Format($"{targetMode.Describe(context)}: {GameText.GetCards(count)} ziehen."),
            () => context.Heroes.CardTable?.DrawByCard(context.Player, context.PreviousTarget, targetMode, count));
    }
}
