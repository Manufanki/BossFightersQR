using System;
using System.Collections.Generic;
using System.Linq;

// The cards of one hero and what the hero thinks of them.
public sealed class SimulatedSeat : CardPiles
{
    public int BaseHandLimit;
    public CardData[] Loot = Array.Empty<CardData>();
    public CardData[] Deck;
    public float KeepValue;

    public int HandLimit => Math.Max(0, BaseHandLimit - Player.HandLimitReduction);
}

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
    public SpecialRule NextPileMode { get; set; }
    public Player LastDrawTarget { get; private set; }
    public SimulatedSeat this[Player player] => _byPlayer[player];

    public bool MovesCardsOf(Player player) => true;

    public SimulatedTable(SimulationCards library, IReadOnlyList<SimulatedSeat> seats, IRandom random)
    {
        Cards = library;
        _random = random;
        Seats = seats;
        _byPlayer = seats.ToDictionary(seat => seat.Player);
        Potions = seats.Count;
    }

    public bool LetsPlayersChoose => false;

    public void Shuffle(List<CardData> cards) => CardPiles.Shuffle(cards, _random);
    public CardData TakeTop(SimulatedSeat seat) => seat.TakeTop(_random);
    public void Draw(SimulatedSeat seat, int count) => seat.Draw(count, _random);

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

    // Slime recovers its lost cards when it is put down, and nobody uses Opas Glasauge.
    public void PrepareSpecial(Player player, SpecialRule rule)
    {
        if (rule == SpecialRule.PlayBestOfThree || rule == SpecialRule.PlayFromDiscardPile)
            NextPileMode = rule;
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
                case BossCardAction.LosePlayedCard: seat.LoseLastPlayedCard(); break;
            }
        }
    }

    public void MoveTop(SimulatedSeat seat, List<CardData> target) => seat.MoveTop(target, _random);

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

    public void DiscardUsedWards()
    {
        foreach (SimulatedSeat seat in Seats)
            seat.DiscardUsedWards();
    }

    public void DropCards()
    {
        foreach (SimulatedSeat seat in Seats)
        {
            seat.DiscardPlayedCards();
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
