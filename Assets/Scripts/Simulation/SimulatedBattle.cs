using System;
using System.Collections.Generic;
using System.Linq;

// Who fights whom, and how.
public sealed class SimulationSetup
{
    public BossData Boss;
    public Difficulty Difficulty;
    public HeroTactic Tactic = HeroTactic.Balanced;
    public (HeroType Hero, ClassType Class)[] Party;

    // The rank of the group: its hero and class cards, and one loot card of every star up to it.
    // Null: the rank of a group that defeated every boss before this one.
    public int? Rank;
    public int GroupRank => Rank ?? Math.Max(0, Boss.rank - 1);

    // The loot of every hero, at most one card of every star. Null: drawn at random.
    public CardData[][] Loot;

    // What lies on the table for all heroes. Null: the items of the rank.
    public IReadOnlyCollection<CardData> Items;
}

public sealed class SimulationResult
{
    public bool IsVictory;
    public int Rounds;
    public float BossHealthLeft;
    public float HeroHealthLeft;

    // The abilities of the boss set each other off without end. Counts as a defeat.
    public bool IsStuck;
    public CardData[][] Loot;
}

// Plays one fight to its end the way a group at the table does.
public sealed class SimulatedBattle
{
    private const int LongestFight = 40;
    private const int MostSteps = 50000;
    private const int SmallestDeck = HeroDeck.SmallestDeck;

    private readonly SimulationCards _library;
    private readonly SimulationSetup _setup;
    private readonly IRandom _random;
    private readonly GameSession _game;
    private readonly SimulatedTable _table;
    private readonly HeroBrain _brain;
    private readonly int _rank;
    private readonly List<CardData> _items;
    private readonly Dictionary<CardData, int> _usesLeft;
    private Player _dwarfTurn;
    private CardData _lastCard;
    private string _title;
    private string _text;
    private int _refusals;

    // For the checks: called after every card with everything a check may want to see.
    public Action<SimulatedBattle, SimulatedSeat, CardData> OnCardPlayed;
    public Action<string> Log;
    public GameSession Game => _game;
    public SimulatedTable Table => _table;
    public int CardsPerDeck { get; }

    public SimulatedBattle(SimulationCards library, SimulationSetup setup, int seed)
    {
        _library = library;
        _setup = setup;
        _random = new SystemRandom(seed);
        _rank = setup.GroupRank;

        CardData[][] loot = setup.Loot ?? DrawLoot(library, _rank, setup.Party.Length, _random);
        List<SimulatedSeat> seats = setup.Party.Select((member, index) => CreateSeat(member, index, loot[index])).ToList();
        CardsPerDeck = seats[0].Deck.Length;
        _items = (setup.Items ?? GetUsualItems()).ToList();
        _usesLeft = _items.Where(item => item.usesPerHero > 0).ToDictionary(item => item, item => item.usesPerHero * seats.Count);
        _table = new SimulatedTable(library, seats, _random);

        _game = new GameSession(new GameSetup
        {
            Boss = setup.Boss,
            Difficulty = setup.Difficulty,
            Players = seats.Select(seat => seat.Player).ToList(),
            // Loot and items can also be made by players.
            Cards = library.All.Union(loot.SelectMany(cards => cards)).Union(_items).ToList(),
            Curses = library.Curses,
            TrackHeroes = true,
            CardTable = _table,
            Random = _random
        });
        _brain = new HeroBrain(_game, _table, setup.Tactic, _random);
        _table.Brain = _brain;
        if (_items.Contains(library.Item("Trinkschlauch")))
            _brain.Waterskin = library.Item("Trinkschlauch");

        foreach (SimulatedSeat seat in seats)
        {
            seat.DrawPile.AddRange(seat.Deck);
            _table.Shuffle(seat.DrawPile);
        }
        _table.DrawUp();

        _game.OnPhaseChanged += phase =>
        {
            if (phase == GamePhase.DropCards)
                _table.DropCards();
            else if (phase == GamePhase.DrawCards)
                _table.DrawUp();
        };
        // The ability of the mage.
        _game.Heroes.OnHealthLost += (player, amount) =>
        {
            if (player.Has(ClassType.Mage))
                _table.Draw(_table[player], 1);
        };
    }

    // A group of rank n owns the loot with up to n stars. There is one copy of every card, so two
    // heroes never have the same one.
    public static CardData[][] DrawLoot(SimulationCards library, int groupRank, int heroes, IRandom random)
    {
        var loot = Enumerable.Range(0, heroes).Select(_ => new List<CardData>()).ToArray();
        for (int stars = 1; stars <= groupRank; stars++)
        {
            List<CardData> left = library.Loot.TryGetValue(stars, out CardData[] cards) ? cards.ToList() : new List<CardData>();
            foreach (List<CardData> hero in loot)
            {
                // Five cards of every star, but up to seven seats.
                if (left.Count == 0)
                    break;
                CardData card = left[random.Range(0, left.Count)];
                left.Remove(card);
                hero.Add(card);
            }
        }
        return loot.Select(hero => hero.ToArray()).ToArray();
    }

    private SimulatedSeat CreateSeat((HeroType Hero, ClassType Class) member, int index, CardData[] loot)
    {
        HeroCardData hero = _library.GetCard(member.Hero, _rank);
        HeroCardData heroClass = _library.GetCard(member.Class, _rank);
        var player = new Player(index + 1, null, member.Hero, member.Class)
        {
            IsHeroUpgraded = hero.stars > 0,
            IsClassUpgraded = heroClass.stars > 0
        };
        player.SetMaxHealth(hero.health + heroClass.health);

        // For every loot card one action card may stay at home, down to 20 cards.
        List<CardData> deck = _library.All.Where(card => !card.isItem
            && (card.heroType == member.Hero && card.classType == ClassType.All || card.classType == member.Class && card.heroType == HeroType.All)).ToList();
        foreach (CardData card in deck.OrderBy(card => HeroBrain.GetWorth(card, _setup.Tactic)).Take(Math.Min(loot.Length, deck.Count + loot.Length - SmallestDeck)).ToArray())
            deck.Remove(card);
        deck.AddRange(loot);

        return new SimulatedSeat
        {
            Player = player,
            BaseHandLimit = hero.handCards + heroClass.handCards,
            Loot = loot,
            Deck = deck.ToArray(),
            KeepValue = deck.Average(card => HeroBrain.GetWorth(card, _setup.Tactic)) * 1.3f
        };
    }

    public SimulationResult Play()
    {
        _game.Start();
        bool isStuck = false;
        for (int step = 0; !_game.IsGameOver; step++)
        {
            isStuck = step > MostSteps;
            if (isStuck || _game.Round > LongestFight)
                _game.ReportDefeat();
            else
                Step();
        }
        if (isStuck)
            Log?.Invoke($"Stuck: {_setup.Boss.bossName}, {_game.CurrentPhase}, round {_game.Round}, last card {_lastCard?.cardName}, last message {_title}: {_text}");

        return new SimulationResult
        {
            IsVictory = _game.Outcome == GameOutcome.Victory,
            Rounds = _game.Round,
            IsStuck = isStuck,
            BossHealthLeft = _game.Boss.CurrentHP / (float)_game.Boss.MaxHP,
            HeroHealthLeft = _game.Players.Sum(player => player.Health) / (float)_game.Players.Sum(player => player.MaxHealth),
            Loot = _table.Seats.Select(seat => seat.Loot).ToArray()
        };
    }

    private void Step()
    {
        GameDialogs dialogs = _game.Dialogs;
        if (dialogs.IsStartPlayerSelectionActive)
            _game.HandlePlayerPanelClicked(_brain.ChooseStartPlayer());
        else if (dialogs.IsSelectingPlayer)
        {
            _game.HandlePlayerPanelClicked(_brain.ChooseTarget(dialogs.ActiveQuestion));
            // Not everyone may be allowed, so somebody else has to do.
            while (dialogs.IsSelectingPlayer && !_game.IsGameOver && _refusals++ < 100)
                _game.HandlePlayerPanelClicked(_brain.ChooseAnyone());
        }
        else if (dialogs.IsSelectingShield)
            _game.TrySelectShieldTarget(_brain.ChooseShield(_table[_game.CurrentPlayer], _lastCard));
        else if (dialogs.IsChoosing)
            Answer(dialogs);
        else if (dialogs.HasActiveMessagePopup)
            Acknowledge(dialogs);
        else if (dialogs.HasActivePhasePopup)
            _game.DismissPhasePopup();
        else if (_game.CanScanCard && _game.CurrentPlayer.HasActionsRemaining)
            TakeAction();
        else
            _game.Tick();
    }

    private void Answer(GameDialogs dialogs)
    {
        Question question = dialogs.ActiveQuestion;
        int answer = _brain.ChooseOption(question, dialogs.ActiveOptions.Count);
        Log?.Invoke($"      ? {dialogs.ActiveMessageTitle}: {dialogs.ActiveMessageText} -> {dialogs.ActiveOptions[answer]}");
        if (question.Kind == QuestionKind.Fire)
        {
            SimulatedSeat seat = _table[question.Hero];
            _table.MoveTop(seat, answer == 0 ? seat.Removed : seat.DiscardPile);
        }
        else if (answer == 0 && question.Kind == QuestionKind.DwarfAttack)
            _dwarfTurn = _game.CurrentPlayer;
        _game.ChooseOption(answer);
        if (question.Kind is QuestionKind.PreventAbility or QuestionKind.PreventLoss)
            _table.DiscardUsedWards();
    }

    private void Acknowledge(GameDialogs dialogs)
    {
        (_title, _text) = (dialogs.ActiveMessageTitle, dialogs.ActiveMessageText);
        Log?.Invoke($"      {_title}: {_text}");
        _game.DismissMessagePopup();
    }

    private void TakeAction()
    {
        SimulatedSeat seat = _table[_game.CurrentPlayer];
        bool isDwarfTurn = _dwarfTurn == seat.Player;
        _dwarfTurn = null;

        if (_game.IsNextCardFromPile)
            PlayFromPile(seat);
        else if (isDwarfTurn)
            PlayFromHand(seat, _brain.ChooseBest(seat, _brain.DwarfCards(seat), out _));
        else
            PlayFreely(seat);
    }

    private void PlayFromPile(SimulatedSeat seat)
    {
        SpecialRule mode = _table.NextPileMode;
        _table.NextPileMode = SpecialRule.None;
        CardData card = null;

        if (mode == SpecialRule.PlayFromDiscardPile && seat.DiscardPile.Count > 0)
        {
            card = _brain.ChooseBest(seat, seat.DiscardPile, out _);
            seat.DiscardPile.Remove(card);
        }
        else if (mode == SpecialRule.PlayBestOfThree)
        {
            var seen = new List<CardData>();
            for (int i = 0; i < 3 && _table.TakeTop(seat) is CardData top; i++)
                seen.Add(top);
            card = seen.Count > 0 ? _brain.ChooseBest(seat, seen, out _) : null;
            seen.Remove(card);
            foreach (CardData other in seen.OrderBy(_brain.GetWorth))
                seat.DrawPile.Insert(_brain.GetWorth(other) >= seat.KeepValue ? seat.DrawPile.Count : 0, other);
        }
        else
            card = _table.TakeTop(seat);

        if (card == null)
            Scan(seat, _library.Pass);
        else
            Scan(seat, card, isRemoved: mode == SpecialRule.PlayFromDiscardPile);
    }

    private void PlayFreely(SimulatedSeat seat)
    {
        Player player = seat.Player;
        CardData item = _brain.ChooseBest(seat, GetItems(player), out float itemScore);

        bool mustDiscard = player.Curses.Any(curse => curse.ForcesDiscard);
        bool isRandom = player.GetTokens(StatusEffectType.Panic) > 0
            || player.Curses.Any(curse => curse.ForcesRandomCard);
        if (seat.Hand.Count < (mustDiscard ? 2 : 1))
        {
            Scan(seat, item);
            return;
        }

        CardData card = null;
        float score;
        if (isRandom)
            score = _brain.ScoreRandom(seat);
        else
            card = _brain.ChooseBest(seat, seat.Hand.Where(other => seat.Hand.Count > 1 || !NeedsAnotherCard(other)), out score);
        if (mustDiscard)
            score -= 1;
        if (card == null && !isRandom || itemScore > score)
        {
            Scan(seat, item);
            return;
        }

        card ??= seat.Hand[_random.Range(0, seat.Hand.Count)];
        if (mustDiscard && _brain.FindWorst(seat, card) is CardData dropped)
        {
            seat.Hand.Remove(dropped);
            seat.DiscardPile.Add(dropped);
        }
        PlayFromHand(seat, card);
    }

    private static bool NeedsAnotherCard(CardData card) => card.description.StartsWith("Du darfst diese Karte nur ausspielen, wenn du zusätzlich", StringComparison.Ordinal);

    private IEnumerable<CardData> GetItems(Player player) => _items.Where(item => (item.heroType == HeroType.All || item.heroType == player.HeroType) && (!_usesLeft.TryGetValue(item, out int left) || left > 0))
        .Prepend(_library.Pass);

    // The items a group of this rank owns.
    private IEnumerable<CardData> GetUsualItems()
    {
        yield return _library.Item("Rucksack");
        yield return _library.Item("Heiltrank");
        if (_rank >= 1)
            yield return _library.Item("Glücksbringer");
        if (_rank >= 2)
            yield return _library.Item("Medizintasche");
        if (_rank >= 3)
            yield return _library.Item("Trinkschlauch");
    }

    private void PlayFromHand(SimulatedSeat seat, CardData card)
    {
        seat.Hand.Remove(card);
        Scan(seat, card);
    }

    private void Scan(SimulatedSeat seat, CardData card, bool isRemoved = false)
    {
        Log?.Invoke($"  R{_game.Round} {seat.Player.DisplayName} ({seat.Player.Health} LP): {card.cardName} [{card.description?.Split('\n')[0]}]");
        _lastCard = card;
        _brain.Remember(card);
        if (_usesLeft.ContainsKey(card))
            _usesLeft[card]--;
        if (_library.IsPotion(card))
            _table.Potions--;
        if (!card.isItem)
            _table.PutDown(seat, card, isRemoved || card.leavesFight);
        if (!_game.UseCardByQrId(card.qrId))
            throw new InvalidOperationException($"The game refused {card.cardName} of {seat.Player.DisplayName}.");
        OnCardPlayed?.Invoke(this, seat, card);
    }
}
