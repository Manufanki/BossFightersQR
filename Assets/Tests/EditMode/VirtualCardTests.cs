using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Decks, hands and piles while the heroes play with virtual cards.
public class VirtualCardTests
{
    private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
    private GameSession _game;

    private VirtualTable Table => _game.Table;
    private Player Hero(int number) => _game.Players[number - 1];
    private CardPiles Piles(int number) => Table[Hero(number)];

    [TearDown]
    public void DestroyAssets()
    {
        foreach (ScriptableObject asset in _assets)
            UnityEngine.Object.DestroyImmediate(asset);
        _assets.Clear();
    }

    private CardData Card(string name, params CardEffect[] effects)
    {
        CardData card = ScriptableObject.CreateInstance<CardData>();
        _assets.Add(card);
        card.name = card.cardName = card.qrId = name;
        card.effects.AddRange(effects);
        return card;
    }

    private CardData Item(string name, params CardEffect[] effects)
    {
        CardData card = Card(name, effects);
        card.isItem = true;
        return card;
    }

    private static EffectValue Value(int value) => new EffectValue { constant = value };
    private CardData Attack(string name, int damage = 1) => Card(name, new AttackCardEffect { damageType = DamageType.Melee, damage = Value(damage) });
    private CardData Slime() => Card("Schleim", new SpecialCardEffect { rule = SpecialRule.RecoverLostCards });

    // Fights without damage. Every hero gets the same deck, whose first card is on top.
    private void Begin(CardData[] deck, int heroes = 2, int rank = 0, CardData[] others = null, HeroType hero = HeroType.All,
        ClassType heroClass = ClassType.All, CurseCardData[] curses = null, int bossDamage = 0, int printed = 0)
    {
        BossData boss = ScriptableObject.CreateInstance<BossData>();
        _assets.Add(boss);
        boss.maxHP = 500;
        boss.attacks.Add(new BossAttack { name = "Hit", minDamage = bossDamage, maxDamage = bossDamage });
        List<Player> players = Enumerable.Range(1, heroes).Select(number => new Player(number, null, hero, heroClass)).ToList();
        CardData[] cards = deck.Concat(others ?? new CardData[0]).ToArray();
        _game = new GameSession(new GameSetup
        {
            Boss = boss,
            Players = players,
            Cards = cards,
            Curses = curses ?? new CurseCardData[0],
            TrackHeroes = true,
            CardTable = new VirtualTable(players, players.Select(player => player.PlayerNumber > heroes - printed ? null : (IReadOnlyList<CardData>)deck).ToList(), cards, rank, new KeepsOrder()),
            Random = new KeepsOrder()
        });
        _game.Start();
    }

    // Shuffling with it leaves the cards as they are, so the last one is on top.
    private sealed class KeepsOrder : IRandom
    {
        public int Range(int minInclusive, int maxExclusive) => maxExclusive - 1;
    }

    private void Settle()
    {
        for (int i = 0; i < 300; i++)
        {
            GameDialogs dialogs = _game.Dialogs;
            if (dialogs.IsChoosing || dialogs.IsSelectingPlayer || dialogs.ActiveCardSelection != null || _game.CanScanCard)
                return;
            if (dialogs.HasActiveMessagePopup)
                _game.DismissMessagePopup();
            else if (dialogs.HasActivePhasePopup)
                _game.DismissPhasePopup();
            else
                _game.Tick();
        }
        Assert.Fail("The fight does not go on.");
    }

    private void StartActions(int hero = 1)
    {
        Settle();
        _game.HandlePlayerPanelClicked(Hero(hero));
        Settle();
    }

    private void Play(CardData card)
    {
        Assert.That(Table.PlayFromHand(card), Is.True, Table.FindObstacle(card));
        Settle();
    }

    private void Choose(params int[] cards)
    {
        Assert.That(_game.ChooseCards(cards), Is.True);
        Settle();
    }

    private void SkipRest(int round = 1)
    {
        for (int i = 0; i < 50 && _game.CurrentPhase == GamePhase.Action && _game.Dialogs.ActiveCardSelection == null; i++)
        {
            Assert.That(Table.SkipAction(), Is.True);
            Settle();
        }
    }

    private CardData[] Attacks(int count) => Enumerable.Range(1, count).Select(number => Attack($"A{number}")).ToArray();

    [Test]
    public void HeroesDrawTheirHandAndPlayFromIt()
    {
        CardData[] deck = Attacks(10);
        Begin(deck);
        Assert.That(Piles(1).Hand, Is.EqualTo(deck.Reverse().Take(6)));
        Assert.That(Piles(1).DrawPile.Count, Is.EqualTo(4));
        Assert.That(Table.PlayFromHand(deck[9]), Is.False, "Nobody has a turn yet.");

        StartActions();
        Assert.That(Table.PlayFromHand(deck[0]), Is.False, "The card is still in the pile.");
        int health = _game.Boss.CurrentHP;
        Play(deck[9]);
        Assert.That(_game.Boss.CurrentHP, Is.EqualTo(health - 1));
        Assert.That(Piles(1).PlayArea, Is.EqualTo(new[] { deck[9] }));
        Assert.That(Hero(1).ActionsRemaining, Is.EqualTo(2));
        Assert.That(_game.CurrentPlayer, Is.SameAs(Hero(2)));
        Assert.That(Piles(2).Hand.Count, Is.EqualTo(6));
    }

    [Test]
    public void TheRoundEndsWithDiscardingAndDrawing()
    {
        CardData[] deck = Attacks(10);
        Begin(deck);
        StartActions();
        Play(deck[9]);
        SkipRest();

        CardSelection selection = _game.Dialogs.ActiveCardSelection;
        Assert.That(selection.Player, Is.SameAs(Hero(1)));
        Assert.That((selection.Minimum, selection.Maximum), Is.EqualTo((0, 5)));
        Assert.That(Piles(1).DiscardPile, Is.EqualTo(new[] { deck[9] }));
        Assert.That(_game.ChooseCards(new[] { 0, 0 }), Is.False, "The same card twice.");
        Choose(0, 2);
        Assert.That(_game.Dialogs.ActiveCardSelection.Player, Is.SameAs(Hero(2)));
        Choose();

        Assert.That(_game.Round, Is.EqualTo(2));
        Assert.That(Piles(1).DiscardPile, Is.EqualTo(new[] { deck[9], deck[8], deck[6] }));
        Assert.That(Piles(1).Hand, Is.EqualTo(new[] { deck[7], deck[5], deck[4], deck[3], deck[2], deck[1] }));
    }

    [Test]
    public void AnEmptyPileIsReplacedByTheDiscardPile()
    {
        CardData[] deck = Attacks(7);
        Begin(deck);
        Piles(1).DiscardPile.AddRange(Piles(1).DrawPile);
        Piles(1).DrawPile.Clear();
        Table.Draw(Hero(1), 3);
        Assert.That(Piles(1).Hand.Count, Is.EqualTo(7));
        Assert.That(Piles(1).DiscardPile, Is.Empty);
    }

    [Test]
    public void ParalysisLowersTheHandLimitAndSlimeStays()
    {
        CardData slime = Slime();
        Begin(Attacks(10), others: new[] { slime });
        StartActions();
        _game.Heroes.AddTokens(Hero(1), StatusEffectType.Slime, 1);
        Assert.That(Piles(1).Hand, Does.Contain(slime));
        Assert.That(Table.SlimePile, Is.EqualTo(VirtualTable.SlimeCards - 1));
        Hero(1).SetTokens(StatusEffectType.Paralysis, 2);
        SkipRest();

        CardSelection selection = _game.Dialogs.ActiveCardSelection;
        Assert.That(selection.Cards, Has.None.SameAs(slime));
        Assert.That(selection.Minimum, Is.EqualTo(3));
        Assert.That(_game.ChooseCards(new[] { 0 }), Is.False);
        Choose(0, 1, 2);
        Assert.That(Piles(1).Hand.Count, Is.EqualTo(4));
    }

    [Test]
    public void SlimeBringsLostCardsBack()
    {
        CardData slime = Slime();
        CardData[] deck = Attacks(10);
        Begin(deck, others: new[] { slime });
        StartActions();
        Table.GiveSlime(Hero(1), 1);
        Table.MoveByBoss(Hero(1), BossCardAction.LoseFromDrawPile, 3);
        Assert.That(Piles(1).Lost.Count, Is.EqualTo(3));
        Play(slime);
        Choose(0, 2);
        Assert.That(Piles(1).Lost, Is.EqualTo(new[] { deck[2] }));
        Assert.That(Piles(1).DiscardPile, Is.EqualTo(new[] { deck[3], deck[1] }));
        Assert.That(Table.SlimePile, Is.EqualTo(VirtualTable.SlimeCards));
    }

    [Test]
    public void TheHeroesChooseWhoDraws()
    {
        CardData draw = Card("Draw", new DrawCardEffect { cardsToDraw = Value(2) });
        Begin(Attacks(9).Append(draw).ToArray());
        StartActions();
        Play(draw);
        Assert.That(_game.Dialogs.IsSelectingPlayer, Is.True);
        _game.HandlePlayerPanelClicked(Hero(2));
        Settle();
        Assert.That(Piles(1).Hand.Count, Is.EqualTo(5));
        Assert.That(Piles(2).Hand.Count, Is.EqualTo(8));
    }

    [Test]
    public void ACardMayRequireAnotherOneToBePutBack()
    {
        CardData costly = Card("Costly", new DrawCardEffect { cardsToDraw = Value(-1), targetMode = TargetMode.ActivePlayer });
        CardData[] deck = Attacks(9).Append(costly).ToArray();
        Begin(deck);
        StartActions();
        Play(costly);
        Choose(1);
        Assert.That(Piles(1).DrawPile.Last(), Is.SameAs(deck[7]));

        SkipToHero(1);
        Piles(1).Hand.Clear();
        Piles(1).Hand.Add(costly);
        Assert.That(Table.FindObstacle(costly), Is.Not.Null);
        Assert.That(Table.PlayFromHand(costly), Is.False);
    }

    private void SkipToHero(int number)
    {
        for (int i = 0; i < 10 && _game.CurrentPlayer != Hero(number); i++)
        {
            Table.SkipAction();
            Settle();
        }
    }

    [Test]
    public void ItemsAreLimitedByRankAndUses()
    {
        CardData potion = Item("Potion", new HealCardEffect { healing = Value(8), targetMode = TargetMode.OnePlayer });
        potion.usesPerHero = 1;
        CardData charm = Item("Charm", new PlayFromPileCardEffect { ignoresLightning = true });
        charm.fromRank = 1;
        CardData bag = Item("Bag", new DrawCardEffect { cardsToDraw = Value(3), targetMode = TargetMode.ActivePlayer });
        bag.fromRank = 2;
        CardData[] deck = Attacks(12);
        Begin(deck, rank: 1, others: new[] { potion, charm, bag });
        StartActions();

        Assert.That(Table.Items, Is.EqualTo(new[] { potion, charm }));
        Assert.That(Table.UseItem(bag), Is.False);
        Assert.That(Table.GetUsesLeft(potion), Is.EqualTo(2));
        for (int i = 0; i < 2; i++)
        {
            Assert.That(Table.UseItem(potion), Is.True);
            Settle();
            _game.HandlePlayerPanelClicked(Hero(1));
            Settle();
        }
        Assert.That(Table.UseItem(potion), Is.False);

        Assert.That(Table.UseItem(charm), Is.True);
        Settle();
        Assert.That(Table.MustPlayFromPile, Is.True);
        Assert.That(Table.PlayFromHand(Piles(1).Hand[0]), Is.False);
        Assert.That(Table.PlayFromPile(), Is.True);
        Settle();
        Assert.That(Piles(1).PlayArea, Is.EqualTo(new[] { deck[5] }));
        Assert.That(Hero(1).ActionsRemaining, Is.EqualTo(1));
    }

    [Test]
    public void OneOfThreeCardsIsPlayedAndTheOthersAreSorted()
    {
        CardData mask = Card("Mask", new SpecialCardEffect { rule = SpecialRule.PlayBestOfThree }, new PlayFromPileCardEffect());
        CardData[] deck = Attacks(9).Append(mask).ToArray();
        Begin(deck);
        StartActions();
        Play(mask);
        Assert.That(Table.PlayFromPile(), Is.True);
        Assert.That(_game.Dialogs.ActiveCardSelection.Cards, Is.EqualTo(new[] { deck[3], deck[2], deck[1] }));
        Choose(1);
        Assert.That(_game.Dialogs.ActiveCardSelection.Cards, Is.EqualTo(new[] { deck[3], deck[1] }));
        Choose(1);
        Assert.That(Piles(1).PlayArea, Is.EqualTo(new[] { mask, deck[2] }));
        Assert.That(Piles(1).DrawPile, Is.EqualTo(new[] { deck[3], deck[0], deck[1] }));
        Assert.That(Hero(1).ActionsRemaining, Is.EqualTo(2));
    }

    [Test]
    public void ACardFromTheDiscardPileLeavesTheFight()
    {
        CardData again = Card("Again", new SpecialCardEffect { rule = SpecialRule.PlayFromDiscardPile }, new PlayFromPileCardEffect());
        CardData[] deck = Attacks(9).Append(again).ToArray();
        Begin(deck);
        Table.MoveByBoss(Hero(1), BossCardAction.DiscardFromDrawPile, 2);
        StartActions();
        Play(again);
        Table.PlayFromPile();
        _game.ChooseOption(0);
        Settle();
        Choose(1);
        Assert.That(Piles(1).Removed, Is.EqualTo(new[] { deck[2] }));
        Assert.That(Piles(1).DiscardPile, Is.EqualTo(new[] { deck[3] }));
        Assert.That(Piles(1).PlayArea, Is.EqualTo(new[] { again }));
    }

    [Test]
    public void SomeCardsAndWardsDoNotReturn()
    {
        CardData once = Attack("Once");
        once.leavesFight = true;
        CardData ward = Card("Ward", new WardCardEffect { ward = Ward.HealthLoss });
        Begin(Attacks(8).Concat(new[] { once, ward }).ToArray());
        StartActions();
        Play(ward);
        Assert.That(Piles(1).Wards.Count, Is.EqualTo(1));
        SkipToHero(1);
        Play(once);
        Assert.That(Piles(1).Removed, Is.EqualTo(new[] { once }));

        _game.Heroes.Damage(Hero(2), 3);
        _game.ChooseOption(0);
        Settle();
        Assert.That(Piles(1).Wards, Is.Empty);
        Assert.That(Piles(1).DiscardPile, Is.EqualTo(new[] { ward }));
        Assert.That(Hero(2).Health, Is.EqualTo(Hero(2).MaxHealth));
    }

    [Test]
    public void PanicLeavesTheChoiceToChance()
    {
        CardData[] deck = Attacks(10);
        Begin(deck);
        StartActions();
        Hero(1).SetTokens(StatusEffectType.Panic, 1);
        Assert.That(Table.PlayFromHand(deck[9]), Is.False);
        Assert.That(Table.PlayRandomCard(), Is.True);
        Settle();
        Assert.That(Piles(1).PlayArea.Count, Is.EqualTo(1));
        Assert.That(Hero(1).GetTokens(StatusEffectType.Panic), Is.Zero);
    }

    [Test]
    public void ACurseCostsAnotherCard()
    {
        CurseCardData curse = ScriptableObject.CreateInstance<CurseCardData>();
        _assets.Add(curse);
        curse.description = "Du musst zuvor 1 andere deiner Handkarten abwerfen.";
        CardData[] deck = Attacks(10);
        Begin(deck);
        StartActions();
        Hero(1).AddCurse(curse);
        Assert.That(Table.PlayFromHand(deck[9]), Is.True);
        Assert.That(_game.Dialogs.ActiveCardSelection.Cards, Has.None.SameAs(deck[9]));
        Choose(0);
        Assert.That(Piles(1).DiscardPile, Is.EqualTo(new[] { deck[8] }));
        Assert.That(Piles(1).PlayArea, Is.EqualTo(new[] { deck[9] }));
    }

    [Test]
    public void TheBossMovesCards()
    {
        CardData[] deck = Attacks(10);
        Begin(deck);
        StartActions();
        Table.MoveByBoss(Hero(1), BossCardAction.RemoveFromDrawPile, 1);
        Assert.That(Piles(1).Removed, Is.EqualTo(new[] { deck[3] }));
        Table.MoveByBoss(Hero(1), BossCardAction.LoseFromHand, 2);
        Choose(0, 1);
        Assert.That(Piles(1).Lost, Is.EqualTo(new[] { deck[9], deck[8] }));
        Table.MoveByBoss(Hero(1), BossCardAction.DiscardFromHand, 9);
        Assert.That(Piles(1).Hand, Is.Empty);
        Assert.That(_game.Dialogs.ActiveCardSelection, Is.Null, "Nothing to choose.");
    }

    [Test]
    public void FireBurnsTheTopCard([Values] bool isRemoved)
    {
        CardData[] deck = Attacks(10);
        Begin(deck);
        StartActions();
        Hero(1).SetTokens(StatusEffectType.Fire, 1);
        SkipRest();
        Assert.That(_game.Dialogs.ActiveMessageText, Does.Contain("„A4“"));
        _game.ChooseOption(isRemoved ? 0 : 1);
        Settle();
        Assert.That(isRemoved ? Piles(1).Removed : Piles(1).DiscardPile, Is.EqualTo(new[] { deck[3] }));
        Assert.That(Hero(1).Health, Is.EqualTo(Hero(1).MaxHealth - (isRemoved ? 0 : 2)));
    }

    [Test]
    public void OnlyTheNeededCardsAreInTheDeck()
    {
        CardData[] cards = Enumerable.Range(1, 20).Select(number => Attack($"A{number}")).ToArray();
        for (int i = 0; i < 20; i++)
        {
            if (i < 10)
                cards[i].heroType = HeroType.Elf;
            else
                cards[i].classType = ClassType.Mage;
        }
        CardData other = Attack("Other"), item = Item("Item"), one = Attack("One"), first = Attack("First"), two = Attack("Two");
        other.heroType = HeroType.Dwarf;
        one.lootStars = first.lootStars = 1;
        two.lootStars = 2;
        CardData[] all = cards.Concat(new[] { other, item, one, first, two, Slime() }).ToArray();
        var elf = new PartyMember { hero = HeroType.Elf, heroClass = ClassType.Mage };
        var dwarf = new PartyMember { hero = HeroType.Dwarf, heroClass = ClassType.Rogue };
        PartyMember[] party = { elf, dwarf };

        Assert.That(HeroDeck.Build(elf, all, 0), Is.EquivalentTo(cards));
        HeroDeck.Toggle(elf, cards[0], all, party);
        Assert.That(HeroDeck.IsBigEnough(HeroDeck.Build(elf, all, 1)), Is.False);
        Assert.That(HeroDeck.Toggle(elf, one, all, party), Is.True);
        Assert.That(HeroDeck.IsBigEnough(HeroDeck.Build(elf, all, 1)), Is.True);
        Assert.That(HeroDeck.Build(elf, all, 0), Has.No.Member(one), "The rank was lowered.");

        // One card of every star, and only one hero can have it.
        Assert.That(HeroDeck.Toggle(dwarf, one, all, party), Is.False);
        HeroDeck.Toggle(elf, first, all, party);
        HeroDeck.Toggle(elf, two, all, party);
        Assert.That(HeroDeck.Build(elf, all, 2).Where(card => card.lootStars > 0), Is.EqualTo(new[] { first, two }));
        Assert.That(HeroDeck.Toggle(dwarf, one, all, party), Is.True);
        HeroDeck.Toggle(elf, two, all, party);
        Assert.That(HeroDeck.Build(elf, all, 2), Has.No.Member(two));

        PartyMember copy = JsonUtility.FromJson<PartyMember>(JsonUtility.ToJson(elf));
        Assert.That(HeroDeck.Build(copy, all, 2), Is.EqualTo(HeroDeck.Build(elf, all, 2)));
        PartyMember old = JsonUtility.FromJson<PartyMember>("{\"hero\":2,\"heroClass\":2}");
        Assert.That(HeroDeck.Build(old, all, 0).Count, Is.EqualTo(20));
    }

    // Ranks 2 and 3 are new: their loot and items, but nothing the group already had.
    [Test]
    public void AHigherRankBringsNewLootToChooseFrom()
    {
        CardData Loot(string name, int stars)
        {
            CardData card = Attack(name);
            card.lootStars = stars;
            return card;
        }
        CardData item = Item("Trank");
        item.fromRank = 2;
        CardData[] cards = { Loot("C", 3), Loot("B", 2), Loot("A", 2), Loot("Alt", 1), Loot("Später", 4), item, Attack("Aktion") };
        var members = new[] { new PartyMember(), new PartyMember() };
        int saves = 0;
        var loot = new VictoryLoot(cards, 1, 3, members, _ => saves++);

        Assert.That(loot.Cards.Select(card => card.name), Is.EqualTo(new[] { "A", "B", "C" }));
        Assert.That(loot.Stars, Is.EqualTo(new[] { 2, 3 }));
        Assert.That(loot.Items, Is.EqualTo(new[] { item }));
        Assert.That(loot.CanChoose, Is.True);

        Assert.That(loot.Choose(members[0], loot.Cards[0]), Is.True);
        Assert.That(loot.Choose(members[1], loot.Cards[0]), Is.False, "There is only one copy.");
        Assert.That(loot.Choose(members[0], loot.Cards[1]), Is.True);
        Assert.That(members[0].loot, Is.EqualTo(new[] { "B" }), "Only one card per star.");
        Assert.That(loot.Choose(members[0], cards[3]), Is.False, "This card is not new.");
        Assert.That(loot.CountChosen(members[0]), Is.EqualTo(1));
        Assert.That(saves, Is.EqualTo(2));
    }

    [Test]
    public void WithoutANewRankThereIsNoLoot()
    {
        CardData card = Attack("A");
        card.lootStars = 1;
        Assert.That(new VictoryLoot(new[] { card }, 1, 1, null, null).IsEmpty, Is.True);
        Assert.That(new VictoryLoot(new[] { card }, 0, 1, null, null).CanChoose, Is.False, "Printed cards are chosen from the box.");
    }

    // Online every player decides for themselves.
    [Test]
    public void HeroesWithPrintedCardsPlayAtTheSameTable()
    {
        CardData draw = Card("Draw", new DrawCardEffect { targetMode = TargetMode.AllPlayers, cardsToDraw = Value(2) });
        CardData[] deck = Attacks(9).Append(draw).ToArray();
        Begin(deck, printed: 1);
        StartActions();
        Assert.That(_game.UsesVirtualCards(Hero(1)), Is.True);
        Assert.That(_game.UsesVirtualCards(Hero(2)), Is.False);
        Assert.That(Table.Seats.Select(piles => piles.Player), Is.EqualTo(new[] { Hero(1) }));

        // The app draws for one hero and tells the other one to do it.
        var messages = new List<string>();
        _game.Dialogs.OnMessagePopupRequested += (title, message) => messages.Add($"{title}: {message}");
        Assert.That(_game.UseCardByQrId(draw.qrId), Is.False, "Virtual cards are not scanned.");
        int hand = Piles(1).Hand.Count;
        Play(draw);
        Assert.That(Piles(1).Hand.Count, Is.EqualTo(hand + 1));
        Assert.That(messages, Has.Some.EqualTo($"{Hero(2).DisplayName}: Ziehe 2 Karten von deinem Stapel."));

        Assert.That(_game.CurrentPlayer, Is.SameAs(Hero(2)));
        Assert.That(Table.SkipAction(), Is.False);
        int health = _game.Boss.CurrentHP;
        Assert.That(_game.UseCardByQrId(deck[0].qrId), Is.True);
        Settle();
        Assert.That(_game.Boss.CurrentHP, Is.EqualTo(health - 1));
        Assert.That(_game.CurrentPlayer, Is.SameAs(Hero(1)));
    }

    [Test]
    public void ChosenItemsReplaceThoseOfTheRank()
    {
        CardData potion = Item("Potion"), charm = Item("Charm");
        charm.fromRank = 5;
        var table = new VirtualTable(new[] { new Player(1) }, new IReadOnlyList<CardData>[] { new CardData[0] }, new[] { potion }, 0, new KeepsOrder(), new[] { charm });
        Assert.That(table.Items, Is.EqualTo(new[] { charm }));
    }
}
