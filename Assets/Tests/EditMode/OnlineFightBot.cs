using System;
using System.Collections.Generic;
using System.Linq;

// Several devices that play one fight online by random taps. All of them must always agree. Also
// used by Tools/BattleSimulator.
public sealed class OnlineFightBot
{
    private sealed class Device
    {
        public OnlineLobby Lobby;
        public OnlineFight Fight;
        public GameSession Game;
        public LobbyFight Source;
    }

    private readonly Random _random;
    private readonly BossData _boss;
    private readonly IReadOnlyCollection<CardData> _cards;
    private readonly HeroCardRegistry _heroCards;
    private readonly IEnumerable<CurseCardData> _curses;
    private readonly FakeLobbyServer _server;
    private readonly List<Device> _devices = new List<Device>();
    private float _time;

    public List<string> Problems { get; } = new List<string>();
    public int Moves { get; private set; }

    public OnlineFightBot(BossData boss, IReadOnlyList<PartyMember> party, IReadOnlyCollection<CardData> cards, HeroCardRegistry heroCards,
        IEnumerable<CurseCardData> curses, int rank, int seed)
    {
        _random = new Random(seed);
        _boss = boss;
        _cards = cards;
        _heroCards = heroCards;
        _curses = curses;
        _server = new FakeLobbyServer(seed, 4) { LostAnswersPerCent = 5 };

        var group = new HeroGroup { name = "Online", rank = rank };
        for (int i = 0; i < party.Count; i++)
        {
            party[i].seat = i;
            party[i].usesPrintedCards = _random.Next(3) == 0;
            group.members.Add(party[i]);
        }
        _devices.Add(new Device { Lobby = OnlineLobby.Found(_server.Connect("device 0"), group) });
        Run(() => _devices[0].Lobby.IsOpen);
        for (int i = 1; i < party.Count; i++)
            AddDevice();

        // The first device plays the heroes nobody takes.
        for (int i = 1; i < party.Count; i++)
            _devices[i].Lobby.Send(LobbyEntryKind.Claim, new LobbySeat { seat = i });
        Run(() => _devices.All(device => !device.Lobby.IsSending && device.Lobby.IsOpen));
        _devices[0].Lobby.Send(LobbyEntryKind.Start, new LobbyFightStart { boss = boss.name ?? "Boss", bossRank = boss.rank, seed = seed, onlyNecessaryMessages = seed % 2 == 0 });
        Run(() => _devices.All(device => device.Lobby.State.Fight != null));
    }

    private Device AddDevice()
    {
        var device = new Device { Lobby = OnlineLobby.Join(_server.Connect($"device {_devices.Count}"), _devices[0].Lobby.Code) };
        _devices.Add(device);
        return device;
    }

    private void Run(Func<bool> isDone)
    {
        for (int i = 0; i < 5000 && !isDone(); i++)
            Step();
        if (!isDone())
            Problems.Add("The lobby does not answer.");
    }

    private void Step()
    {
        _time += 0.1f;
        _server.Step();
        foreach (Device device in _devices)
            device.Lobby.Update(_time);
    }

    public void Play(int longestFight = 20)
    {
        foreach (Device device in _devices)
            Open(device);

        for (int i = 0; i < 60000 && Problems.Count == 0 && _devices.Exists(device => !device.Game.IsGameOver) && _devices[0].Game.Round <= longestFight; i++)
        {
            Step();
            foreach (Device device in _devices)
                if (!device.Game.IsGameOver && _random.Next(3) == 0)
                    Tap(device);

            // Somebody reloads the page in the middle of the fight.
            if (_random.Next(400) == 0)
                Reload(_devices[_random.Next(_devices.Count)]);
            Compare();
        }
        if (Problems.Count > 0)
            return;

        if (_devices[0].Game.Round > longestFight)
            return;
        Run(() => _devices.All(device => device.Lobby.State.Fight == null));
        bool isVictory = _devices[0].Game.Outcome == GameOutcome.Victory;
        if (_devices.Exists(device => device.Lobby.State.Group.victories.Count != (isVictory ? 1 : 0)))
            Problems.Add("The victory was not recorded once.");
        Moves = _devices[0].Source.Moves.Count;
    }

    private void Open(Device device)
    {
        LobbyFight fight = device.Lobby.State.Fight;
        device.Source = fight;
        device.Game = OnlineFightSetup.Create(fight, _boss, _cards, _curses, _heroCards, new PhaseInstructions(), 3);
        device.Fight = new OnlineFight(device.Lobby, fight, device.Game);
        device.Lobby.OnChanged += device.Fight.CatchUp;
    }

    private void Reload(Device device)
    {
        int index = _devices.IndexOf(device);
        if (device.Lobby.State.Fight == null || _devices.Exists(other => other.Game.IsGameOver))
            return;

        device.Lobby.OnChanged -= device.Fight.CatchUp;
        device.Lobby = OnlineLobby.Join(_server.Connect($"device {index}"), device.Lobby.Code);
        Run(() => device.Lobby.IsOpen);
        // The others may have finished the fight in the meantime.
        if (device.Lobby.State.Fight != null)
            Open(device);
    }

    private void Tap(Device device)
    {
        FightMove move = Choose(device);
        if (move != null)
            device.Fight.Submit(move);
    }

    private FightMove Choose(Device device)
    {
        GameSession game = device.Game;
        GameDialogs dialogs = game.Dialogs;
        if (_random.Next(200) == 0)
            return FightMove.Correct(Pick(game.Players), _random.Next(1, 30));
        if (dialogs.IsSelectingPlayer)
            return FightMove.Of(FightAction.ChoosePlayer, Pick(game.Players).PlayerNumber);
        if (dialogs.IsSelectingShield)
            return FightMove.Of(FightAction.ChooseShield, _random.Next(0, 3));
        if (dialogs.ActiveCardSelection is CardSelection selection)
            return new FightMove
            {
                action = FightAction.ChooseCards,
                cards = Enumerable.Range(0, selection.Cards.Count).OrderBy(_ => _random.Next()).Take(_random.Next(selection.Minimum, selection.Maximum + 1)).ToArray()
            };
        if (dialogs.IsChoosing)
            return FightMove.Of(FightAction.ChooseOption, _random.Next(0, dialogs.ActiveOptions.Count));
        if (dialogs.HasActiveMessagePopup)
            return FightMove.Of(FightAction.DismissMessage);
        if (dialogs.HasActivePhasePopup)
            return FightMove.Of(FightAction.DismissPhase);
        if (!game.IsWaitingForCard)
            return null;

        Player player = game.CurrentPlayer;
        if (!game.UsesVirtualCards(player))
            return FightMove.Play(FightAction.ScanCard, Pick(_cards.Where(card => !card.isItem && (card.heroType == player.HeroType || card.classType == player.ClassType)).ToList()).qrId);
        if (game.Table.MustPlayFromPile)
            return FightMove.Of(FightAction.PlayFromPile);
        if (game.Table.MustPlayRandomCard(player) && game.Table[player].Hand.Count > 0 && _random.Next(3) > 0)
            return FightMove.Of(FightAction.PlayRandomCard);
        CardData[] hand = game.Table[player].Hand.Where(card => game.Table.FindObstacle(card) == null).ToArray();
        if (hand.Length > 0)
            return FightMove.Play(FightAction.PlayHandCard, Pick(hand).name);
        return FightMove.Of(FightAction.SkipAction);
    }

    // Devices that have seen the same moves show the same fight.
    private void Compare()
    {
        foreach (IGrouping<int, Device> group in _devices.GroupBy(device => device.Source.Moves.Count))
            if (group.Select(device => FightMove.GetCheck(device.Game)).Distinct().Count() > 1)
                Problems.Add($"Different fights after {group.Key} moves in round {group.First().Game.Round}.");
        if (_devices.Exists(device => device.Fight.IsOutOfStep))
            Problems.Add("A device is out of step.");
    }

    private T Pick<T>(IReadOnlyList<T> items) => items[_random.Next(0, items.Count)];
}
