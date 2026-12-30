using System;
using System.Collections.Generic;
using System.Linq;

// The cards of one hero: everything the players hold in their hands instead of the app.
public sealed class SimulatedSeat
{
    public Player Player;
    public int BaseHandLimit;
    public readonly List<CardData> Hand = new List<CardData>();

    // The last card is on top.
    public readonly List<CardData> DrawPile = new List<CardData>();
    public readonly List<CardData> DiscardPile = new List<CardData>();
    public readonly List<CardData> PlayArea = new List<CardData>();
    public readonly List<CardData> Lost = new List<CardData>();
    public readonly List<CardData> Removed = new List<CardData>();
    public readonly List<(Ward Ward, CardData Card)> Wards = new List<(Ward, CardData)>();
    public CardData[] Loot = Array.Empty<CardData>();
    public CardData[] Deck;
    public float KeepValue;

    public int HandLimit => Math.Max(0, BaseHandLimit - Player.HandLimitReduction);

    public IEnumerable<CardData> AllCards => Hand.Concat(DrawPile).Concat(DiscardPile).Concat(PlayArea).Concat(Lost)
        .Concat(Removed).Concat(Wards.Select(ward => ward.Card));
}

// How the next card from the pile is chosen.
public enum PileMode { Top, BestOfThree, FromDiscardPile }

// The physical table of one fight.
public sealed class SimulatedTable : ICardTable
{
    public const int SlimeCards = 20;

    private readonly IRandom _random;
    private readonly Dictionary<Player, SimulatedSeat> _byPlayer;

    public SimulationCards Cards { get; }
    public IReadOnlyList<SimulatedSeat> Seats { get; }
    public HeroBrain Brain { get; set; }
    public int SlimePile { get; private set; } = SlimeCards;
    public int Potions { get; set; }
    public PileMode NextPileMode { get; set; }
    public Player LastDrawTarget { get; private set; }
    public SimulatedSeat this[Player player] => _byPlayer[player];

    public SimulatedTable(SimulationCards library, IReadOnlyList<SimulatedSeat> seats, IRandom random)
    {
        Cards = library;
        _random = random;
        Seats = seats;
        _byPlayer = seats.ToDictionary(seat => seat.Player);
        Potions = seats.Count;
    }

    public void Shuffle(List<CardData> cards)
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = _random.Range(0, i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }

    // Null if both piles are empty.
    public CardData TakeTop(SimulatedSeat seat)
    {
        if (seat.DrawPile.Count == 0)
        {
            seat.DrawPile.AddRange(seat.DiscardPile);
            seat.DiscardPile.Clear();
            Shuffle(seat.DrawPile);
        }
        if (seat.DrawPile.Count == 0)
            return null;

        CardData card = seat.DrawPile[^1];
        seat.DrawPile.RemoveAt(seat.DrawPile.Count - 1);
        return card;
    }

    public void Draw(SimulatedSeat seat, int count)
    {
        for (int i = 0; i < count && TakeTop(seat) is CardData card; i++)
            seat.Hand.Add(card);
    }

    public void DrawByCard(Player player, Player previousTarget, TargetMode mode, int count)
    {
        IEnumerable<SimulatedSeat> targets = mode switch
        {
            TargetMode.ActivePlayer => new[] { this[player] },
            TargetMode.AllPlayers => Seats,
            TargetMode.PreviousTarget when previousTarget != null => new[] { this[previousTarget] },
            _ => new[] { Brain.ChooseWhoDraws(count) }
        };
        foreach (SimulatedSeat seat in targets)
        {
            LastDrawTarget = seat.Player;
            Draw(seat, count);
            for (int i = 0; i > count && Brain.FindWorst(seat) is CardData card; i--)
            {
                seat.Hand.Remove(card);
                seat.DrawPile.Add(card);
            }
        }
    }

    public void PrepareSpecial(string description)
    {
        if (description.StartsWith("Schau dir die obersten 3 Karten", StringComparison.Ordinal))
            NextPileMode = PileMode.BestOfThree;
        else if (description.StartsWith("Spiele 1 Karte aus deinem Ablagestapel", StringComparison.Ordinal))
            NextPileMode = PileMode.FromDiscardPile;
    }

    public void MoveByBoss(Player player, BossCardAction action, int count)
    {
        SimulatedSeat seat = this[player];
        for (int i = 0; i < count; i++)
        {
            switch (action)
            {
                case BossCardAction.DrawCards: Draw(seat, 1); break;
                case BossCardAction.DiscardFromDrawPile: MoveTop(seat, seat.DiscardPile); break;
                case BossCardAction.RemoveFromDrawPile: MoveTop(seat, seat.Removed); break;
                case BossCardAction.LoseFromDrawPile: MoveTop(seat, seat.Lost); break;
                case BossCardAction.DiscardFromHand: MoveWorst(seat, seat.DiscardPile); break;
                case BossCardAction.LoseFromHand: MoveWorst(seat, seat.Lost); break;
                case BossCardAction.LosePlayedCard:
                    if (seat.PlayArea.Count > 0)
                    {
                        seat.Lost.Add(seat.PlayArea[^1]);
                        seat.PlayArea.RemoveAt(seat.PlayArea.Count - 1);
                    }
                    break;
            }
        }
    }

    public void MoveTop(SimulatedSeat seat, List<CardData> target)
    {
        if (TakeTop(seat) is CardData card)
            target.Add(card);
    }

    private void MoveWorst(SimulatedSeat seat, List<CardData> target)
    {
        if (Brain.FindWorst(seat) is CardData card)
        {
            seat.Hand.Remove(card);
            target.Add(card);
        }
    }

    public void GiveSlime(Player player, int count)
    {
        for (int i = 0; i < count && SlimePile > 0; i++, SlimePile--)
            this[player].Hand.Add(Cards.Slime);
    }

    // Puts a card that was just played where it belongs.
    public void PutDown(SimulatedSeat seat, CardData card, bool isRemoved)
    {
        if (Cards.IsSlime(card))
        {
            SlimePile++;
            foreach (CardData lost in seat.Lost.OrderByDescending(Brain.GetWorth).Take(2).ToArray())
            {
                seat.Lost.Remove(lost);
                seat.DiscardPile.Add(lost);
            }
        }
        else if (card.effects.OfType<WardCardEffect>().FirstOrDefault() is WardCardEffect ward)
            seat.Wards.Add((ward.ward, card));
        else if (isRemoved)
            seat.Removed.Add(card);
        else
            seat.PlayArea.Add(card);
    }

    // Wards the app took away go to the discard pile.
    public void DiscardUsedWards()
    {
        foreach (SimulatedSeat seat in Seats)
            for (int i = seat.Wards.Count - 1; i >= 0; i--)
                if (!seat.Player.HasWard(seat.Wards[i].Ward))
                {
                    seat.DiscardPile.Add(seat.Wards[i].Card);
                    seat.Wards.RemoveAt(i);
                }
    }

    public void DropCards()
    {
        foreach (SimulatedSeat seat in Seats)
        {
            seat.DiscardPile.AddRange(seat.PlayArea);
            seat.PlayArea.Clear();
            foreach (CardData card in Brain.ChooseDiscards(seat))
            {
                seat.Hand.Remove(card);
                seat.DiscardPile.Add(card);
            }
        }
    }

    public void DrawUp()
    {
        foreach (SimulatedSeat seat in Seats)
            Draw(seat, seat.HandLimit - seat.Hand.Count);
    }
}
