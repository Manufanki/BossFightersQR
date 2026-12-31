using System.Collections.Generic;
using System.Linq;

// The cards of one hero: everything the players hold in their hands if they do not use virtual cards.
public class CardPiles
{
    public Player Player;
    public readonly List<CardData> Hand = new List<CardData>();

    // The last card is on top.
    public readonly List<CardData> DrawPile = new List<CardData>();
    public readonly List<CardData> DiscardPile = new List<CardData>();
    public readonly List<CardData> PlayArea = new List<CardData>();
    public readonly List<CardData> Lost = new List<CardData>();
    public readonly List<CardData> Removed = new List<CardData>();
    public readonly List<(Ward Ward, CardData Card)> Wards = new List<(Ward, CardData)>();

    public IEnumerable<CardData> AllCards => Hand.Concat(DrawPile).Concat(DiscardPile).Concat(PlayArea).Concat(Lost)
        .Concat(Removed).Concat(Wards.Select(ward => ward.Card));

    public static void Shuffle(List<CardData> cards, IRandom random)
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = random.Range(0, i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }

    // An empty draw pile is replaced by the discard pile. Null if both are empty.
    public CardData TakeTop(IRandom random)
    {
        if (DrawPile.Count == 0)
        {
            DrawPile.AddRange(DiscardPile);
            DiscardPile.Clear();
            Shuffle(DrawPile, random);
        }
        if (DrawPile.Count == 0)
            return null;

        CardData card = DrawPile[DrawPile.Count - 1];
        DrawPile.RemoveAt(DrawPile.Count - 1);
        return card;
    }

    public void Draw(int count, IRandom random)
    {
        for (int i = 0; i < count && TakeTop(random) is CardData card; i++)
            Hand.Add(card);
    }

    public void MoveTop(List<CardData> target, IRandom random)
    {
        if (TakeTop(random) is CardData card)
            target.Add(card);
    }

    public void LoseLastPlayedCard()
    {
        if (PlayArea.Count == 0)
            return;

        Lost.Add(PlayArea[PlayArea.Count - 1]);
        PlayArea.RemoveAt(PlayArea.Count - 1);
    }

    // Wards the app took away go to the discard pile.
    public void DiscardUsedWards()
    {
        for (int i = Wards.Count - 1; i >= 0; i--)
            if (!Player.HasWard(Wards[i].Ward))
            {
                DiscardPile.Add(Wards[i].Card);
                Wards.RemoveAt(i);
            }
    }

    public void DiscardPlayedCards()
    {
        DiscardPile.AddRange(PlayArea);
        PlayArea.Clear();
    }
}
