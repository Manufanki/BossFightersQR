using System;

// Instructs the player to draw cards from their physical draw pile.
[Serializable]
public class DrawCardEffect : CardEffect
{
    public EffectValue cardsToDraw;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        // Physical draw piles are handled by the players; the app only reports the instruction.
        context.Report($"{targetMode.Describe(context)}: {GameText.GetCards(context.Evaluate(cardsToDraw))} ziehen.");
    }
}
