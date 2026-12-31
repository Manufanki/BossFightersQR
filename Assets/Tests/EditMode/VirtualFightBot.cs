using System;
using System.Collections.Generic;
using System.Linq;

// Plays a fight with virtual cards by random taps, like players who try everything. No card may ever
// get lost. Also used by Tools/BattleSimulator.
public sealed class VirtualFightBot
{
    private readonly Random _random;
    private readonly Dictionary<Player, List<CardData>> _decks;

    public GameSession Game { get; }
    public VirtualTable Table => Game.Table;
    public HashSet<CardData> PlayedCards { get; } = new HashSet<CardData>();
    public List<string> Problems { get; } = new List<string>();

    public VirtualFightBot(BossData boss, IReadOnlyList<PartyMember> party, IReadOnlyCollection<CardData> cards, HeroCardRegistry heroCards,
        IEnumerable<CurseCardData> curses, int rank, int seed, bool onlyNecessaryMessages = false)
    {
        _random = new Random(seed);
        // Every hero takes random loot and leaves some cards at home.
        foreach (PartyMember member in party)
        {
            for (int stars = 1; stars <= rank; stars++)
                HeroDeck.Toggle(member, Pick(HeroDeck.GetLoot(cards, stars)), cards, party);
            foreach (CardData card in HeroDeck.GetActionCards(cards, member).OrderBy(_ => _random.Next()).Take(HeroDeck.Build(member, cards, rank).Count - HeroDeck.SmallestDeck))
                HeroDeck.Toggle(member, card, cards, party);
        }

        List<Player> players = party.Select((member, index) =>
        {
            var player = new Player(index + 1, null, member.hero, member.heroClass);
            player.UseCards(heroCards.GetCard(member.hero, rank), heroCards.GetCard(member.heroClass, rank));
            return player;
        }).ToList();
        List<List<CardData>> decks = party.Select(member => HeroDeck.Build(member, cards, rank)).ToList();
        _decks = players.Zip(decks, (player, deck) => (player, deck)).ToDictionary(pair => pair.player, pair => pair.deck);

        var random = new SystemRandom(seed);
        Game = new GameSession(new GameSetup
        {
            Boss = boss,
            Players = players,
            Cards = cards,
            Curses = curses,
            TrackHeroes = true,
            OnlyNecessaryMessages = onlyNecessaryMessages,
            CardTable = new VirtualTable(players, decks, cards, rank, random),
            Random = random
        });
    }

    public void Play(int longestFight = 30)
    {
        Game.Start();
        for (int i = 0; i < 20000 && !Game.IsGameOver && Game.Round <= longestFight && Problems.Count == 0; i++)
        {
            Tap();
            Check();
        }
        if (!Game.IsGameOver && Game.Round <= longestFight)
            Problems.Add($"Stuck in round {Game.Round}, {Game.CurrentPhase}: {Game.Dialogs.ActiveMessageTitle} {Game.Dialogs.ActiveMessageText}");
    }

    private void Tap()
    {
        GameDialogs dialogs = Game.Dialogs;
        if (dialogs.IsSelectingPlayer)
            Game.HandlePlayerPanelClicked(Pick(Game.Players));
        else if (dialogs.IsSelectingShield)
            Game.TrySelectShieldTarget((ShieldType)_random.Next(0, 3));
        else if (dialogs.ActiveCardSelection is CardSelection selection)
        {
            int count = _random.Next(selection.Minimum, selection.Maximum + 1);
            if (!Game.ChooseCards(Enumerable.Range(0, selection.Cards.Count).OrderBy(_ => _random.Next()).Take(count).ToList()))
                Problems.Add($"{selection.Title}: {count} of {selection.Cards.Count} cards were refused.");
        }
        else if (dialogs.IsChoosing)
            Game.ChooseOption(_random.Next(0, dialogs.ActiveOptions.Count));
        else if (dialogs.HasActiveMessagePopup && (!Game.IsWaitingForCard || _random.Next(2) == 0))
            Game.DismissMessagePopup();
        else if (dialogs.HasActivePhasePopup)
            Game.DismissPhasePopup();
        else if (Game.IsWaitingForCard)
            TakeAction();
        else
            Game.Tick();
    }

    private void TakeAction()
    {
        // The message is confirmed by the next card, and that may start something else.
        if (!Game.ContinueToNextCard())
            return;

        Player player = Game.CurrentPlayer;
        CardPiles piles = Table[player];
        CardData item = Pick(Table.GetItems(player).ToList());
        if (_random.Next(6) == 0 && Table.FindItemObstacle(item) == null)
            Expect(Table.UseItem(item), item.cardName);
        else if (Table.MustPlayFromPile)
            Expect(Table.PlayFromPile(), "the draw pile");
        else if (Table.MustPlayRandomCard(player) && Table.PlayRandomCard())
            PlayedCards.UnionWith(piles.PlayArea);
        else if (piles.Hand.Where(card => Table.FindObstacle(card) == null).ToList() is { Count: > 0 } playable)
            Expect(Table.PlayFromHand(Pick(playable)), "a hand card");
        else
            Expect(Table.SkipAction(), "skipping");
        PlayedCards.UnionWith(piles.PlayArea.Concat(piles.Removed));
    }

    private void Expect(bool accepted, string what)
    {
        if (!accepted)
            Problems.Add($"{what} was refused in round {Game.Round}.");
    }

    // While somebody chooses, cards may lie in the open.
    private void Check()
    {
        if (Game.HasPendingSteps || Game.IsGameOver)
            return;

        int slime = 0;
        foreach (CardPiles piles in Table.Seats)
        {
            List<CardData> all = piles.AllCards.ToList();
            slime += all.RemoveAll(card => VirtualTable.HasRule(card, SpecialRule.RecoverLostCards));
            if (!all.OrderBy(card => card.qrId).SequenceEqual(_decks[piles.Player].OrderBy(card => card.qrId)))
                Problems.Add($"Round {Game.Round}: {piles.Player.DisplayName} has {all.Count} instead of {_decks[piles.Player].Count} cards.");
        }
        if (slime + Table.SlimePile != VirtualTable.SlimeCards)
            Problems.Add($"Round {Game.Round}: {slime + Table.SlimePile} slime cards.");
    }

    private T Pick<T>(IReadOnlyList<T> items) => items[_random.Next(0, items.Count)];
}
