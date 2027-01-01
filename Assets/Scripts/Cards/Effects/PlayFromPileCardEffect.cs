using System;

// Someone immediately plays cards from their pile instead of their hand.
[Serializable]
public class PlayFromPileCardEffect : CardEffect
{
    public TargetMode targetMode = TargetMode.ActivePlayer;
    public int cards = 1;
    public bool ignoresLightning;

    public override void Resolve(IEffectContext context)
    {
        if (targetMode == TargetMode.ActivePlayer)
        {
            context.Report(Texts.Format($"{context.Player.DisplayName}: Spiele jetzt {Describe()}."), () => Grant(context, context.Player));
            return;
        }

        context.ChoosePlayer(Texts.Format($"Wählt einen Helden. Er spielt nacheinander die obersten {GameText.GetCards(cards)} seines Nachziehstapels."),
            new Question(QuestionKind.PlayFromPile), target => Grant(context, target));
    }

    private string Describe() => cards == 1 ? Texts.Get("die Karte") : Texts.Format($"die {cards} Karten");

    private void Grant(IEffectContext context, Player target)
    {
        for (int i = 0; i < cards; i++)
            context.GrantExtraTurn(target, CardPlay.FromPile(ignoresLightning));
    }
}
