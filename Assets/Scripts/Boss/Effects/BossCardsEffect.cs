using System;

// What the heroes do with their physical cards.
public enum BossCardAction
{
    DiscardFromDrawPile,
    RemoveFromDrawPile,
    LoseFromDrawPile,
    DiscardFromHand,
    LoseFromHand,
    DrawCards,
    LosePlayedCard
}

// Tells the heroes to discard, remove, lose or draw cards. Lost cards go to the Lost pile.
[Serializable]
public class BossCardsEffect : BossHeroEffect
{
    public BossCardAction action;
    public BossEffectValue cards;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int count = context.Evaluate(cards);
        return Prepare(context, who => Texts.Format($"{Describe(GameText.GetCards(count))} (gilt für {who})."), cards.IsVariable,
            player => context.Heroes.CardTable?.MoveByBoss(player, action, count));
    }

    private string Describe(string count)
    {
        switch (action)
        {
            case BossCardAction.DiscardFromDrawPile: return Texts.Format($"Legt {count} vom Nachziehstapel auf den Ablagestapel");
            case BossCardAction.RemoveFromDrawPile: return Texts.Format($"Entfernt {count} vom Nachziehstapel aus dem Spiel");
            case BossCardAction.LoseFromDrawPile: return Texts.Format($"Legt {count} vom Nachziehstapel auf den Stapel „Verloren“");
            case BossCardAction.DiscardFromHand: return Texts.Format($"Werft {count} aus der Hand ab");
            case BossCardAction.LoseFromHand: return Texts.Format($"Legt {count} aus der Hand auf den Stapel „Verloren“");
            case BossCardAction.LosePlayedCard: return Texts.Get("Legt die gerade gespielte Karte auf den Stapel „Verloren“");
            default: return Texts.Format($"Zieht {count}");
        }
    }

    public override void Check(BossNames names) => cards.Check(names);
}
