using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// Who fights whom, and how.
public sealed class BattleSetup
{
    public BossData Boss;
    public Difficulty Difficulty;
    public Tactic Tactic;
    public (HeroType Hero, ClassType Class)[] Party;

    // The loot of every hero, at most one card of every star. Null: drawn at random.
    public CardData[][] Loot;
}

public sealed class BattleResult
{
    public bool IsVictory;
    public int Rounds;
    public float BossHealthLeft;
    public float HeroHealthLeft;
    public CardData[][] Loot;
}

// Plays one fight to its end the way a group at the table does.
public sealed class Battle
{
    private const int LongestFight = 40;
    private const int MostSteps = 200000;
    private const int SmallestDeck = 20;

    private static readonly FieldInfo TurnsField = typeof(ActionPhase).GetField("_turns", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo MachineField = typeof(GameSession).GetField("_phaseStateMachine", BindingFlags.Instance | BindingFlags.NonPublic);
    private static FieldInfo _nextPlayField;

    private readonly Library _library;
    private readonly BattleSetup _setup;
    private readonly IRandom _random;
    private readonly GameSession _game;
    private readonly Table _table;
    private readonly Brain _brain;
    private readonly PhaseStateMachine _machine;
    private readonly int _rank;
    private Player _dwarfTurn;
    private CardData _lastCard;
    private string _title;
    private string _text;

    // For the checks: called after every card with everything a check may want to see.
    public Action<Battle, Seat, CardData> OnCardPlayed;
    public Action<string> Log;
    public GameSession Game => _game;
    public Table Table => _table;
    public int CardsPerDeck { get; }

    public Battle(Library library, BattleSetup setup, int seed)
    {
        _library = library;
        _setup = setup;
        _random = new SystemRandom(seed);
        _rank = Math.Max(0, setup.Boss.rank - 1);

        CardData[][] loot = setup.Loot ?? DrawLoot(library, setup.Boss.rank, setup.Party.Length, _random);
        List<Seat> seats = setup.Party.Select((member, index) => CreateSeat(member, index, loot[index])).ToList();
        CardsPerDeck = seats[0].Deck.Length;
        _table = new Table(library, seats, _random);
        Table.Current = _table;

        _game = new GameSession(new GameSetup
        {
            Boss = setup.Boss,
            Difficulty = setup.Difficulty,
            Players = seats.Select(seat => seat.Player).ToList(),
            Cards = library.Cards,
            Curses = library.Curses,
            TrackHeroes = true,
            Random = _random
        });
        _machine = (PhaseStateMachine)MachineField.GetValue(_game);
        _brain = new Brain(_game, _table, setup.Tactic, _random);
        _table.Brain = _brain;
        if (setup.Boss.rank >= 4)
            _brain.Waterskin = library.Item("Trinkschlauch");

        foreach (Seat seat in seats)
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

    // Before boss n the group owns the loot with fewer than n stars. There is one copy of every
    // card, so two heroes never have the same one.
    public static CardData[][] DrawLoot(Library library, int bossRank, int heroes, IRandom random)
    {
        var loot = Enumerable.Range(0, heroes).Select(_ => new List<CardData>()).ToArray();
        for (int stars = 1; stars < bossRank; stars++)
        {
            var left = library.Loot[stars].ToList();
            foreach (List<CardData> hero in loot)
            {
                CardData card = left[random.Range(0, left.Count)];
                left.Remove(card);
                hero.Add(card);
            }
        }
        return loot.Select(cards => cards.ToArray()).ToArray();
    }

    private Seat CreateSeat((HeroType Hero, ClassType Class) member, int index, CardData[] loot)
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
        List<CardData> deck = _library.Cards.Where(card => !card.isItem
            && (card.heroType == member.Hero && card.classType == ClassType.All || card.classType == member.Class && card.heroType == HeroType.All)).ToList();
        foreach (CardData card in deck.OrderBy(card => Brain.GetWorth(card, _setup.Tactic)).Take(Math.Min(loot.Length, deck.Count + loot.Length - SmallestDeck)).ToArray())
            deck.Remove(card);
        deck.AddRange(loot);

        return new Seat
        {
            Player = player,
            BaseHandLimit = hero.handCards + heroClass.handCards,
            Loot = loot,
            Deck = deck.ToArray(),
            KeepValue = deck.Average(card => Brain.GetWorth(card, _setup.Tactic)) * 1.3f
        };
    }

    public BattleResult Play()
    {
        Table.Current = _table;
        _game.Start();
        for (int step = 0; !_game.IsGameOver; step++)
        {
            if (_game.Round > LongestFight)
                _game.ReportDefeat();
            else if (step > MostSteps)
                throw new InvalidOperationException($"Stuck: {_setup.Boss.bossName}, {_game.CurrentPhase}, round {_game.Round}, last card {_lastCard?.cardName}, last message {_title}: {_text}");
            else
                Step();
        }

        return new BattleResult
        {
            IsVictory = _game.Outcome == GameOutcome.Victory,
            Rounds = _game.Round,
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
            _game.HandlePlayerPanelClicked(_brain.ChooseTarget(_title, _text));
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
        string question = dialogs.ActiveMessageText;
        int answer = _brain.ChooseOption(dialogs.ActiveMessageTitle, question, dialogs.ActiveOptions);
        Log?.Invoke($"      ? {dialogs.ActiveMessageTitle}: {question} -> {dialogs.ActiveOptions[answer]}");
        if (dialogs.ActiveMessageTitle == "Feuer")
        {
            Seat seat = _table.Seats.First(other => question.StartsWith(other.Player.DisplayName + ":"));
            _table.MoveTop(seat, answer == 0 ? seat.Removed : seat.DiscardPile);
        }
        else if (answer == 0 && question.Contains("Die Attacke ist ganz abgewehrt"))
            _dwarfTurn = _game.CurrentPlayer;
        _game.ChooseOption(answer);
        if (question.Contains("ablegen, "))
            _table.DiscardUsedWards();
    }

    private void Acknowledge(GameDialogs dialogs)
    {
        (_title, _text) = (dialogs.ActiveMessageTitle, dialogs.ActiveMessageText);
        Log?.Invoke($"      {_title}: {_text}");

        // Attacks can bring slime cards, which the app only tells.
        if (_text.Contains(" erleidet ") && _text.Contains("Schleimkarte"))
        {
            Seat seat = _table.Seats.First(other => _text.StartsWith(other.Player.DisplayName + " "));
            BossAttack attack = _setup.Boss.attacks.Concat(_setup.Boss.forms.SelectMany(form => form.attacks)).First(other => other.name == _title);
            _table.GiveSlime(seat.Player, attack.statusTokens);
        }
        _game.DismissMessagePopup();
    }

    private bool IsNextCardFromPile()
    {
        object turn = ((System.Collections.IEnumerable)TurnsField.GetValue(_machine.CurrentPhase)).Cast<object>().First();
        _nextPlayField ??= turn.GetType().GetField("NextPlay");
        return ((CardPlay)_nextPlayField.GetValue(turn)).IsFromPile;
    }

    private void TakeAction()
    {
        Seat seat = _table[_game.CurrentPlayer];
        bool isDwarfTurn = _dwarfTurn == seat.Player;
        _dwarfTurn = null;

        if (IsNextCardFromPile())
            PlayFromPile(seat);
        else if (isDwarfTurn)
            PlayFromHand(seat, _brain.ChooseBest(seat, _brain.DwarfCards(seat), out _));
        else
            PlayFreely(seat);
    }

    private void PlayFromPile(Seat seat)
    {
        PileMode mode = _table.NextPileMode;
        _table.NextPileMode = PileMode.Top;
        CardData card = null;

        if (mode == PileMode.FromDiscardPile && seat.DiscardPile.Count > 0)
        {
            card = _brain.ChooseBest(seat, seat.DiscardPile, out _);
            seat.DiscardPile.Remove(card);
        }
        else if (mode == PileMode.BestOfThree)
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
            Scan(seat, card, isRemoved: mode == PileMode.FromDiscardPile);
    }

    private void PlayFreely(Seat seat)
    {
        Player player = seat.Player;
        CardData item = _brain.ChooseBest(seat, GetItems(), out float itemScore);

        bool mustDiscard = player.Curses.Any(curse => curse.rule == CurseRule.TextOnly && curse.description.Contains("abwerfen"));
        bool isRandom = player.GetTokens(StatusEffectType.Panic) > 0
            || player.Curses.Any(curse => curse.rule == CurseRule.TextOnly && curse.description.Contains("zufällige"));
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

    private static bool NeedsAnotherCard(CardData card) => card.description.StartsWith("Du darfst diese Karte nur ausspielen, wenn du zusätzlich");

    // The items a group owns before this boss. The training fight has none.
    private IEnumerable<CardData> GetItems()
    {
        int boss = _setup.Boss.rank;
        yield return _library.Pass;
        if (boss >= 1)
            yield return _library.Item("Rucksack");
        if (boss >= 1 && _table.Potions > 0)
            yield return _library.Item("Heiltrank");
        if (boss >= 2)
            yield return _library.Item("Glücksbringer");
        if (boss >= 3)
            yield return _library.Item("Medizintasche");
        if (boss >= 4)
            yield return _library.Item("Trinkschlauch");
    }

    private void PlayFromHand(Seat seat, CardData card)
    {
        seat.Hand.Remove(card);
        Scan(seat, card);
    }

    private void Scan(Seat seat, CardData card, bool isRemoved = false)
    {
        Log?.Invoke($"  R{_game.Round} {seat.Player.DisplayName} ({seat.Player.Health} LP): {card.cardName} [{card.description?.Split('\n')[0]}]");
        _lastCard = card;
        _brain.Remember(card);
        if (card.name == "Heiltrank")
            _table.Potions--;
        if (!card.isItem)
            _table.PutDown(seat, card, isRemoved || card.description.Contains("für den restlichen Bosskampf aus dem Spiel") && !card.effects.Exists(effect => effect is PlayFromPileCardEffect { targetMode: TargetMode.ActivePlayer }));
        if (!_game.UseCardByQrId(card.qrId))
            throw new InvalidOperationException($"The game refused {card.cardName} of {seat.Player.DisplayName}.");
        OnCardPlayed?.Invoke(this, seat, card);
    }
}
