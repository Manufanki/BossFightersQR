using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Walks through the real menu scene up to the fight.
public class MenuSceneTests
{
    private static readonly string[] SavedKeys = { "Groups", "HeroCards", "LastParty", QuickItems.Key };

    private VisualElement _root;
    private string[] _savedValues;
    private bool _savedVirtualCards;

    // The scene uses the real data of this computer, so it is restored after each test.
    [UnitySetUp]
    public IEnumerator LoadMenu()
    {
        _savedValues = SavedKeys.Select(key => PlayerPrefs.GetString(key, string.Empty)).ToArray();
        foreach (string key in SavedKeys)
            PlayerPrefs.DeleteKey(key);
        _savedVirtualCards = new GameSettings().VirtualCards;
        new GameSettings().VirtualCards = false;
        FightRequest.Current = null;
        SceneManager.sceneLoaded += KeepCameraOff;
        yield return Load(GameScenes.Menu);
    }

    [TearDown]
    public void Restore()
    {
        new GameSettings().VirtualCards = _savedVirtualCards;
        SceneManager.sceneLoaded -= KeepCameraOff;
        FightRequest.Current = null;
        LobbyRunner.Leave();
        LobbyRunner.Service = null;
        for (int i = 0; i < SavedKeys.Length; i++)
        {
            PlayerPrefs.DeleteKey(SavedKeys[i]);
            if (_savedValues[i].Length > 0)
                PlayerPrefs.SetString(SavedKeys[i], _savedValues[i]);
        }
    }

    private static void KeepCameraOff(Scene scene, LoadSceneMode mode) =>
        Object.FindAnyObjectByType<QRCodeReader>().enabled = false;

    private IEnumerator Load(string scene)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        yield return FindRoot();
    }

    private IEnumerator FindRoot()
    {
        _root = null;
        Object.FindAnyObjectByType<PanelRenderer>().RegisterUIReloadCallback((renderer, root, version) => _root = root);
        for (int i = 0; i < 30 && _root == null; i++)
            yield return null;
        Assert.That(_root, Is.Not.Null, "The UI was not loaded.");
        yield return null;
    }

    // The language is chosen in the menu and stays for the fight and the next start.
    [UnityTest]
    public IEnumerator TheGameSpeaksEnglishAfterChoosingIt()
    {
        string german = _root.Q<BannerCard>("campaign-card").Query<Label>().ToList().Select(label => label.text).First(text => text.Length > 0);
        try
        {
            yield return Click("settings-button");
            yield return Click("language-english-button");
            yield return null;
            yield return FindRoot();

            Assert.That(Texts.Language, Is.EqualTo(Language.English));
            Assert.That(_root.Query<Label>().ToList().Select(label => label.text), Does.Contain("Settings").And.Not.Contain("Einstellungen").And.Not.Contain(german));
            yield return Click(_root.Q<BannerCard>("campaign-card"));
            yield return Click(_root.Q("boss-list").Q<BannerCard>());
            Assert.That(_root.Q<Label>("legend-text").text, Does.Contain("training ground"));
        }
        finally
        {
            GameLanguage.Choose(Language.German);
        }
    }

    [UnityTest]
    public IEnumerator FromTheOverviewToTheFightAndBack()
    {
        // Nobody needs a group to look around.
        Assert.That(IsVisible("overview-screen"), Is.True);
        Assert.That(IsVisible("overview-group-star"), Is.False);

        yield return Click(_root.Q<BannerCard>("campaign-card"));
        Assert.That(IsVisible("boss-list-screen"), Is.True);
        yield return Click(_root.Q("boss-list").Q<BannerCard>());
        Assert.That(IsVisible("boss-info-screen"), Is.True);

        Label health = _root.Q<Label>("boss-info-health");
        Assert.That(health.text, Is.EqualTo("60"));
        Assert.That(_root.Q<Label>("boss-info-enrage-round").text, Is.EqualTo("4"));
        Assert.That(_root.Q("boss-info-status-effects").childCount, Is.EqualTo(1));
        yield return Click("difficulty-beginner");
        Assert.That(health.text, Is.EqualTo("48"));
        yield return Click("difficulty-insane");
        Assert.That(health.text, Is.EqualTo("78"));

        // Only the fight asks for heroes, and creates a group for them.
        yield return Click("start-fight-button");
        Assert.That(IsVisible("table-screen"), Is.True);
        yield return Click("menu-popup-close");
        yield return SeatHero("Lisa", "Elf", "Magier", 1);
        yield return SeatHero("Ben", "Troll", "Krieger", 4);
        yield return Click("table-next-button");
        Assert.That(IsVisible("boss-info-screen"), Is.True);
        yield return Click("start-fight-button");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        Assert.That(session.Boss.MaxHP, Is.EqualTo(78));
        Assert.That(session.Players.Select(player => (player.DisplayName, player.HeroType, player.ClassType)), Is.EqualTo(new[]
        {
            ("Lisa", HeroType.Elf, ClassType.Mage), ("Ben", HeroType.Troll, ClassType.Warrior)
        }));

        Assert.That(session.Players.Select(player => (player.MaxHealth, player.HandLimit)), Is.EqualTo(new[] { (21, 7), (26, 5) }));

        session.Boss.TakeDamage(78, DamageType.True);
        Assert.That(session.Outcome, Is.EqualTo(GameOutcome.Victory));
        yield return null;
        yield return Click("close-message-popup-button");
        Assert.That(IsVisible("back-to-menu-button"), Is.True);
        yield return Click("back-to-menu-button");
        yield return WaitForScene(GameScenes.Menu);
        Assert.That(IsVisible("boss-list-screen"), Is.True);
        Assert.That(_root.Q<Label>("boss-list-group").text, Is.EqualTo("Gruppe 1"));
        Assert.That(new GroupStore().Active.victories.Single().boss, Is.EqualTo("00 Mr Puppet"));
        Assert.That(IsVisible("menu-popup"), Is.False);
    }

    [UnityTest]
    public IEnumerator EveryGroupHasItsOwnHeroesAndRank()
    {
        yield return OpenNewGroup();
        _root.Q<TextField>("group-name-input").value = "Kücken Crew";
        yield return Click("group-table-button");
        yield return SeatHero("Lisa", "Elf", "Magier", 1);
        yield return Click("table-next-button");
        for (int i = 0; i < 5; i++)
            yield return Click(_root.Q("group-rank-row").Q<Button>("stepper-plus"));
        Assert.That(_root.Q("group-heroes").Query<Label>().ToList().Select(label => label.text), Has.Some.Contains("26 Leben, 7 Handkarten"));
        yield return Click("group-next-button");
        Assert.That(IsVisible("overview-screen"), Is.True);
        Assert.That(_root.Q<Label>("overview-group-name").text, Is.EqualTo("Kücken Crew"));
        Assert.That(_root.Q<Label>("overview-group-star").text, Is.EqualTo("5"));

        yield return OpenNewGroup();
        yield return Click("group-next-button");
        Assert.That(_root.Q<Label>("overview-group-star").text, Is.EqualTo("0"));
        Assert.That(Object.FindAnyObjectByType<MenuHUD>().Party.IsEmpty, Is.True);

        yield return Click("group-button");
        yield return Click(_root.Q("group-list").Q<Button>("choose-group-button"));
        Assert.That(_root.Q<Label>("overview-group-name").text, Is.EqualTo("Kücken Crew"));
        Assert.That(Object.FindAnyObjectByType<MenuHUD>().Party.GetMember(1).name, Is.EqualTo("Lisa"));

        yield return Click("group-button");
        yield return Click(_root.Q("group-list").Q<Button>("edit-group-button"));
        yield return Click("delete-group-button");
        yield return ChooseOption("Löschen");
        Assert.That(IsVisible("group-list-screen"), Is.True);
        Assert.That(_root.Q("group-list").childCount, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator AVictoryOverAStrongerBossRaisesTheRankAndTellsWhichCardsToSwap()
    {
        yield return OpenNewGroup();
        yield return Click("group-table-button");
        yield return SeatHero("Lisa", "Elf", "Magier", 1);
        var groups = new GroupStore();
        GameScenes.OpenFight(new FightRequest
        {
            Party = Object.FindAnyObjectByType<MenuHUD>().Party,
            GroupId = groups.Active.id,
            Boss = Resources.Load<BossData>("Bosses/03 Der Ätherdrache")
        });
        yield return WaitForScene(GameScenes.Fight);
        groups.Active.RecordVictory(FightRequest.Current.Boss, Difficulty.Advanced);
        groups.Save();
        GameScenes.OpenMenu();
        yield return WaitForScene(GameScenes.Menu);

        Assert.That(IsVisible("menu-popup"), Is.True);
        Assert.That(_root.Q<Label>("menu-popup-text").text, Does.Contain("Rang 3").And.Contain("„Erfahrene Elfe“ statt „Wald-Elfe“"));
        Assert.That(_root.Q<Label>("overview-group-star").text, Is.EqualTo("3"));
    }

    [UnityTest]
    public IEnumerator UnknownCardsAreLearnedByAskingOnce()
    {
        var reader = Object.FindAnyObjectByType<QRCodeReader>();
        Assert.That(reader.IsScanningEnabled, Is.False);
        yield return OpenTable();
        Assert.That(reader.IsScanningEnabled, Is.True);
        var party = Object.FindAnyObjectByType<MenuHUD>().Party;

        yield return Scan("unknown-elf");
        Assert.That(IsVisible("menu-popup"), Is.True);
        Assert.That(reader.IsScanningEnabled, Is.False);
        yield return ChooseOption("Elf");
        Assert.That(party.Draft.hero, Is.EqualTo(HeroType.Elf));
        Assert.That(reader.IsScanningEnabled, Is.True);

        yield return Click("clear-hero-button");
        Assert.That(party.Draft.IsEmpty, Is.True);
        yield return Scan("another-code");
        yield return ChooseOption("Druide");
        yield return Scan("unknown-elf");
        Assert.That(IsVisible("menu-popup"), Is.False);
        Assert.That(party.Draft.HasCards, Is.True);
    }

    [UnityTest]
    public IEnumerator PrintedHeroAndClassCardsAreKnown()
    {
        yield return OpenTable();
        HeroCardData[] cards = Resources.LoadAll<HeroCardData>("HeroCards");
        yield return Scan(cards.First(card => card.heroType == HeroType.Troll && !card.IsUpgrade).qrId);
        yield return Scan(cards.First(card => card.classType == ClassType.Druid && !card.IsUpgrade).qrId);

        PartyMember draft = Object.FindAnyObjectByType<MenuHUD>().Party.Draft;
        Assert.That((draft.hero, draft.heroClass), Is.EqualTo((HeroType.Troll, ClassType.Druid)));
        Assert.That(IsVisible("menu-popup"), Is.False);

        // The upgrade is the same hero, but the rank decides whether it counts.
        yield return Scan(cards.First(card => card.heroType == HeroType.Dwarf && card.IsUpgrade).qrId);
        Assert.That(draft.hero, Is.EqualTo(HeroType.Dwarf));
        Assert.That(_root.Q<Label>("menu-popup-title").text, Is.EqualTo("Rang zu niedrig"));
    }

    [UnityTest]
    public IEnumerator PlayingCardsAreNotAcceptedAtTheTable()
    {
        yield return OpenTable();
        yield return Scan(Resources.LoadAll<CardData>("Cards").First().qrId);
        Assert.That(_root.Q<Label>("menu-popup-title").text, Is.EqualTo("Falsche Karte"));
        Assert.That(Object.FindAnyObjectByType<MenuHUD>().Party.Draft.IsEmpty, Is.True);
    }

    // Choosing a rank is enough. The monster stays for a rematch until the next one.
    [UnityTest]
    public IEnumerator TheQuickGameInventsAMonsterOfTheChosenRank()
    {
        QuickMonster.Forget();
        new GroupStore().Create();
        yield return Load(GameScenes.Menu);
        SeatHeroes(2);
        yield return Click("quick-game-card");
        Assert.That(IsVisible("quick-game-screen"), Is.True);
        Assert.That(IsVisible("quick-last"), Is.False);
        Assert.That(_root.Q("quick-rank-1").ClassListContains("quick-rank--chosen"), Is.True, "One more than the rank of the group.");
        List<CardView> items = _root.Q("quick-items").Query<Button>("quick-item").ToList().Cast<CardView>().ToList();
        Assert.That(items.Where(tile => tile.IsSelected).Select(tile => tile.Card.name), Is.EquivalentTo(new[] { "Heiltrank", "Rucksack" }), "The items of the rank.");
        yield return Click(items.Single(tile => tile.Card.name == "Heiltrank"));
        yield return Click(items.Single(tile => tile.Card.name == "Trinkschlauch"));
        yield return Click("quick-rank-4");
        yield return Click("quick-game-start-button");
        Assert.That(_root.Q("quick-game-start-button").enabledSelf, Is.False);
        for (float end = Time.realtimeSinceStartup + 60; !IsVisible("boss-info-screen") && Time.realtimeSinceStartup < end;)
            yield return null;
        Assert.That(IsVisible("boss-info-screen"), Is.True);
        BossData boss = QuickMonster.Current.Boss;
        Assert.That(boss.rank, Is.EqualTo(4));
        Assert.That(boss.fightPicture, Is.Not.Null);
        Assert.That(_root.Q<Label>("boss-info-name").text, Is.EqualTo(boss.bossName));
        Assert.That(IsVisible("legend-panel"), Is.False, "No text covers the new monster.");
        yield return Click("legend-ribbon");
        Assert.That(IsVisible("legend-panel"), Is.True);

        yield return Click("start-fight-button");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        // With printed cards the others are refused.
        yield return ReachAction(session);
        CardData[] game = Resources.LoadAll<CardData>("Cards/Items");
        Assert.That(session.UseCardByQrId(game.Single(card => card.name == "Heiltrank").qrId), Is.False);
        Assert.That(_root.Q<Label>("message-popup-title").text, Is.EqualTo("Gegenstand nicht dabei"));
        session.DismissMessagePopup();
        Assert.That(session.UseCardByQrId(game.Single(card => card.name == "Trinkschlauch").qrId), Is.True);
        session.Boss.TakeDamage(session.Boss.MaxHP * 20, DamageType.True);
        for (int i = 0; i < 5 && session.Outcome != GameOutcome.Victory; i++)
            session.Boss.LoseHP(session.Boss.MaxHP);
        Assert.That(session.Outcome, Is.EqualTo(GameOutcome.Victory));
        Assert.That(new GroupStore().Active.victories, Is.Empty);
        Assert.That(new GroupStore().Active.rank, Is.EqualTo(0));

        GameScenes.OpenMenu();
        yield return WaitForScene(GameScenes.Menu);
        Assert.That(IsVisible("quick-game-screen"), Is.True);
        Assert.That(_root.Q("quick-rank-4").ClassListContains("quick-rank--chosen"), Is.True);
        Assert.That(_root.Q("quick-items").Query<Button>("quick-item").ToList().Cast<CardView>().Where(tile => tile.IsSelected).Select(tile => tile.Card.name), Is.EquivalentTo(new[] { "Trinkschlauch", "Rucksack" }));
        yield return Click("quick-last-card");
        Assert.That(_root.Q<Label>("boss-info-name").text, Is.EqualTo(boss.bossName));
        yield return Click("boss-info-back-button");
        Assert.That(IsVisible("quick-game-screen"), Is.True);

        // Leaving the screen ends the search.
        yield return Click("quick-game-start-button");
        yield return Click("quick-game-back-button");
        yield return Wait(5);
        Assert.That(IsVisible("overview-screen"), Is.True);
        Assert.That(QuickMonster.Current.Boss, Is.SameAs(boss));
        QuickMonster.Forget();
    }

    [UnityTest]
    public IEnumerator TheMenuFitsPhonesAndTablets(
        [Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "960x600")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return Wait(5);
        AssertFits("group-button", "settings-button");
        yield return Click("quick-game-card");
        yield return Wait(5);
        AssertFits("quick-game-back-button", "quick-rank-1", "quick-rank-5", "quick-rank-6", "quick-rank-10", "quick-hint", "quick-game-start-button");
        yield return Click("quick-game-back-button");
        yield return Click("group-button");
        yield return Wait(5);
        AssertFits("group-list-back-button", "group-list-hint", "lobby-code-input", "join-lobby-button", "new-group-button");
        yield return Click("new-group-button");
        yield return Wait(5);
        AssertFits("group-back-button", "group-rank-star", "group-name-input", "group-rank-row", "delete-group-button", "group-next-button");
        yield return Click("group-table-button");
        yield return SeatHero("Lisa", "Elf", "Magier", 0);
        yield return Wait(5);

        AssertFits(Enumerable.Range(0, Party.SeatCount).Select(seat => $"seat-{seat}")
            .Concat(new[] { "camera-panel", "player-name-input", "table-next-button", "table-hint" }).ToArray());

        yield return Click("table-next-button");
        yield return Click("group-next-button");
        yield return Click(_root.Q<BannerCard>("campaign-card"));
        yield return Wait(5);
        AssertFits("boss-list-back-button", "boss-list-star", "boss-list-title", "boss-list-settings-button");
        yield return Click(_root.Q("boss-list").Q<BannerCard>());
        yield return Wait(5);
        AssertFits("boss-info-back-button", "boss-info-name", "boss-info-health", "legend-ribbon", "legend-panel", "tips-ribbon",
            "abilities-ribbon", "analysis-ribbon", "difficulty-beginner", "difficulty-insane", "start-fight-button");
    }

    [UnityTest]
    public IEnumerator TheChancesAppearForEveryRank()
    {
        yield return Click(_root.Q<BannerCard>("campaign-card"));
        yield return Click(_root.Q("boss-list").Q<BannerCard>());
        Assert.That(IsVisible("analysis-panel"), Is.False);
        yield return Click("analysis-ribbon");
        Assert.That(IsVisible("analysis-panel"), Is.True);

        List<Label> chances = _root.Q("analysis-ranks").Query<Label>(className: "analysis-chance").ToList();
        Assert.That(chances, Has.Count.EqualTo(HeroGroup.MaxRank + 1));
        for (float end = Time.realtimeSinceStartup + 30; chances.Exists(chance => chance.text == "…") && Time.realtimeSinceStartup < end;)
            yield return null;
        Assert.That(chances.Select(chance => chance.text), Has.All.EndsWith("%"));
        Assert.That(_root.Q<Label>("analysis-text").text, Does.Contain("Beliebige Gruppen"));
    }

    // The fight has to stay playable with a full table.
    [UnityTest]
    public IEnumerator SevenHeroesFitIntoTheFight(
        [Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "960x600")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Party party = Object.FindAnyObjectByType<MenuHUD>().Party;
        for (int seat = 0; seat < Party.SeatCount; seat++)
        {
            party.SetHero(HeroType.Halfing);
            party.SetClass(ClassType.Warrior);
            party.SetName($"Ein langer Na{seat}");
            party.TapSeat(seat);
        }
        GameScenes.OpenFight(new FightRequest
        {
            Party = party,
            HeroCards = new HeroCardRegistry(Resources.LoadAll<HeroCardData>("HeroCards")),
            Boss = Resources.Load<BossData>("Bosses/00 Mr Puppet")
        });
        yield return WaitForScene(GameScenes.Fight);

        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        session.Heroes.SetAutomatic(true);
        foreach (Player player in session.Players)
            player.SetTokens(StatusEffectType.Poison, 2);
        yield return Wait(5);
        session.Heroes.SetAutomatic(false);
        session.Heroes.SetAutomatic(true);
        yield return Wait(5);

        // The names and hand limits of seven heroes are the longest instruction.
        AssertOnScreen(_root.Q("close-phase-popup-button"), "close-phase-popup-button");
        AssertOnScreen(_root.Q("phase-popup-message"), "phase-popup-message");

        // Every hero on their own, because the container of the heroes covers the whole screen.
        AssertFits(_root.Q("player-row").Children().Concat(new[] { "camera-panel", "melee-shield-icon", "magic-shield-icon",
            "round-panel", "report-defeat-button", "boss-health", "settings-button" }.Select(name => _root.Q(name))).ToArray());
        AssertFits(_root.Query("hero-hand").ToList().Concat(new[] { "round-panel", "report-defeat-button", "boss-health",
            "settings-button" }.Select(name => _root.Q(name))).ToArray());
        Assert.That(_root.Q("hero-hand").Q<Label>().text, Is.EqualTo(session.Players[0].HandLimit.ToString()));
    }

    [UnityTest]
    public IEnumerator VirtualCardsNeedADeckBeforeTheFight()
    {
        yield return Click("settings-button");
        yield return Click("cards-virtual-button");
        Assert.That(new GameSettings().VirtualCards, Is.True);
        Assert.That(_root.Q<Button>("track-manual-button").enabledSelf, Is.False);
        yield return Click("close-settings-button");

        // Rank 1, so there is one star of loot.
        yield return OpenNewGroup();
        yield return Click(_root.Q("group-rank-row").Q<Button>("stepper-plus"));
        yield return Click("group-table-button");
        yield return SeatHero("Lisa", "Elf", "Magier", 1);
        yield return SeatHero("Ben", "Troll", "Krieger", 4);
        yield return Click("table-next-button");
        yield return Click("group-next-button");
        yield return OpenDecks();

        List<CardView> tiles = Tiles("deck-sections");
        Assert.That(tiles, Has.Count.EqualTo(25), "10 of the hero, 10 of the class, 5 loot.");
        Assert.That(tiles.Count(tile => tile.IsSelected), Is.EqualTo(20));
        CardView action = tiles.First(tile => tile.Card.lootStars == 0);
        CardView[] loot = tiles.Where(tile => tile.Card.lootStars == 1).ToArray();

        yield return Click(action);
        Assert.That(action.IsSelected, Is.False);
        Assert.That(_root.Q<Label>("deck-missing").text, Does.Contain("es fehlt 1"));
        yield return Click("deck-start-button");
        Assert.That(IsVisible("deck-screen"), Is.True, "The deck is too small.");

        yield return Click(loot[0]);
        yield return Click(loot[1]);
        Assert.That(loot.Count(tile => tile.IsSelected), Is.EqualTo(1), "Only one card per star.");
        Assert.That(loot[1].IsSelected, Is.True);
        Assert.That(_root.Q<Label>("deck-count").text, Does.StartWith("20 "));

        // There is only one copy of a loot card.
        yield return Click(_root.Query<Button>("deck-hero").AtIndex(1));
        CardView taken = Tiles("deck-sections").Single(tile => tile.Card == loot[1].Card);
        yield return Click(taken);
        Assert.That(taken.IsSelected, Is.False);
        Assert.That(new GroupStore().Active.members[0].loot, Is.EqualTo(new[] { loot[1].Card.name }));

        yield return Click("deck-start-button");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        Assert.That(session.Heroes.IsAutomatic, Is.True);
        Assert.That(IsVisible("camera-panel"), Is.False);
        Assert.That(session.Table.Seats[0].AllCards, Has.Some.SameAs(loot[1].Card).And.None.SameAs(action.Card));
        Assert.That(session.Table.Seats.Select(seat => seat.Hand.Count), Is.EqualTo(session.Players.Select(VirtualTable.GetHandLimit)));
    }

    [UnityTest]
    public IEnumerator TheHandOpensWithATapOnTheCardsBesideTheHero()
    {
        yield return StartVirtualFight(2);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        Player first = session.Players[0], second = session.Players[1];
        yield return ReachAction(session);
        yield return TapHero(1);
        Assert.That(IsVisible("hand-panel"), Is.False, "A tap on the hero only chooses them.");
        Assert.That(_root.Query("hero-hand").ToList().Select(hand => hand.Q<Label>().text),
            Is.EqualTo(session.Players.Select(player => session.Table[player].Hand.Count.ToString())));

        yield return TapHand(1);
        Assert.That(IsVisible("hand-panel"), Is.True);
        Assert.That(_root.Q<Label>("hand-title").text, Does.StartWith(second.DisplayName));
        Assert.That(Tiles("hand-cards").Select(tile => tile.Card), Is.EqualTo(session.Table[second].Hand));
        yield return Click(Tiles("hand-cards")[0]);
        Assert.That(IsVisible("card-popup-play"), Is.False, "It is not their turn.");
        yield return Click("card-popup-close");
        yield return Click("hand-minimize-button");
        Assert.That(IsVisible("hand-panel"), Is.False);

        yield return TapHand(0);
        Assert.That(_root.Q<Label>("draw-pile-count").text, Is.EqualTo(session.Table[first].DrawPile.Count.ToString()));
        CardView playable = Tiles("hand-cards").First(tile => session.Table.FindObstacle(tile.Card) == null);
        yield return Click(playable);
        Assert.That(IsVisible("card-popup"), Is.True);
        yield return Click("card-popup-play");
        Assert.That(IsVisible("card-popup"), Is.False);
        Assert.That(session.Table[first].Hand, Has.None.SameAs(playable.Card));
        Assert.That(_root.Q("hero-hand").Q<Label>().text, Is.EqualTo(session.Table[first].Hand.Count.ToString()));
    }

    private List<CardView> Items() => _root.Q("hand-cards").Query<Button>("item-card").ToList().Cast<CardView>().ToList();

    [UnityTest]
    public IEnumerator ItemsAreCardsInTheirOwnTab()
    {
        yield return StartVirtualFight(2);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        yield return ReachAction(session);
        yield return TapHand(0);
        Assert.That(Items(), Is.Empty);
        yield return Click("items-tab");
        Assert.That(Items().Select(tile => tile.Card), Is.EqualTo(session.Table.GetItems(session.Players[0])));
        Assert.That(IsVisible("hand-piles"), Is.False);
        CardView potion = Items().Single(tile => tile.Card.name == "Heiltrank");
        Assert.That(potion.Q<Label>("card-badge").text, Is.EqualTo("2×"));
        CardView bag = Items().Single(tile => tile.Card.name == "Rucksack");
        int cards = session.Table[session.Players[0]].Hand.Count;
        yield return Click(bag);
        yield return Click("card-popup-play");
        for (int i = 0; i < 20; i++)
        {
            if (session.Dialogs.HasActiveMessagePopup)
                session.DismissMessagePopup();
            yield return null;
        }
        Assert.That(session.Table[session.Players[0]].Hand.Count, Is.GreaterThan(cards));
        Assert.That(Items(), Is.Empty, "The new cards are on the other tab.");
        Assert.That(IsVisible("hand-piles"), Is.True);
    }

    // The boss falls, the chest appears, and the heroes take their new cards out of it.
    [UnityTest]
    public IEnumerator AVictoryBringsAChestWithNewCards(
        [Values("390x844", "360x640", "844x390", "1024x768")] string size, [Values] bool virtualCards)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        var groups = new GroupStore();
        HeroGroup group = groups.Create();
        Party party = SeatHeroes(3);
        group.members = party.Members.ToList();
        groups.Save();
        CardData[] cards = Resources.LoadAll<CardData>("Cards");
        GameScenes.OpenFight(new FightRequest
        {
            Party = party,
            GroupId = group.id,
            HeroCards = new HeroCardRegistry(Resources.LoadAll<HeroCardData>("HeroCards")),
            Decks = virtualCards ? party.Members.Select(member => (IReadOnlyList<CardData>)HeroDeck.Build(member, cards, 0)).ToList() : null,
            Boss = Resources.Load<BossData>("Bosses/01 Der Prinz")
        });
        yield return null;
        yield return WaitForScene(GameScenes.Fight);
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        yield return Wait(5);
        session.Boss.LoseHP(session.Boss.CurrentHP);
        Assert.That(session.Outcome, Is.EqualTo(GameOutcome.Victory));
        Assert.That(new GroupStore().Find(group.id).rank, Is.EqualTo(1));

        for (float end = Time.realtimeSinceStartup + 10; !IsVisible("loot-window") && Time.realtimeSinceStartup < end;)
            yield return null;
        // It falls from above and bounces.
        for (float end = Time.realtimeSinceStartup + 5; _root.Q("loot-chest-picture").resolvedStyle.translate.y != 0 && Time.realtimeSinceStartup < end;)
            yield return null;
        AssertOnScreen(_root.Q("loot-title"), "loot-title");
        AssertOnScreen(_root.Q("loot-chest-picture"), "loot-chest-picture");
        AssertOnScreen(_root.Q("loot-hint"), "loot-hint");
        yield return Click("loot-chest");
        for (float end = Time.realtimeSinceStartup + 5; !IsVisible("loot-content") && Time.realtimeSinceStartup < end;)
            yield return null;
        List<CardView> tiles = Tiles("loot-cards");
        for (float end = Time.realtimeSinceStartup + 10; tiles.Exists(tile => tile.ClassListContains("card--in-chest")) && Time.realtimeSinceStartup < end;)
            yield return null;
        yield return new WaitForSecondsRealtime(1.5f);

        Assert.That(tiles.Count(tile => tile.Card.lootStars == 1), Is.EqualTo(5));
        Assert.That(tiles.Select(tile => tile.ClassListContains("card--in-chest")), Has.None.True);
        AssertOnScreen(_root.Q("loot-done-button"), "loot-done-button");
        Assert.That(_root.Q("loot-scroll").worldBound.height, Is.GreaterThan(150), "Not even one card is visible.");
        Assert.That(IsVisible("loot-heroes"), Is.EqualTo(virtualCards));
        if (!virtualCards)
            yield break;

        AssertFits("loot-title", "loot-text", "loot-heroes", "loot-scroll", "loot-done-button");
        yield return Click(tiles[1]);
        Assert.That(tiles[1].IsSelected, Is.True);
        yield return Click(_root.Q("loot-heroes")[1]);
        Assert.That(tiles[1].IsSelected, Is.False, "It belongs to the first hero.");
        yield return Click(tiles[1]);
        yield return Click(tiles[2]);
        List<PartyMember> saved = new GroupStore().Find(group.id).members;
        Assert.That(saved[0].loot, Is.EqualTo(new[] { tiles[1].Card.name }));
        Assert.That(saved[1].loot, Is.EqualTo(new[] { tiles[2].Card.name }));
    }

    [UnityTest]
    public IEnumerator TheOpenHandFollowsTheTurnsAndAsksWhatToDiscard()
    {
        yield return StartVirtualFight(2);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        yield return ReachAction(session);
        yield return TapHand(0);
        yield return Click("skip-action-button");
        yield return Wait(3);
        Assert.That(session.CurrentPlayer, Is.SameAs(session.Players[1]));
        Assert.That(_root.Q<Label>("hand-title").text, Does.StartWith(session.Players[1].DisplayName));

        // The end of the round asks what they discard.
        for (int i = 0; i < 50 && session.Dialogs.ActiveCardSelection == null; i++)
        {
            if (session.CanScanCard)
                yield return Click("skip-action-button");
            else if (IsVisible("message-popup") && IsVisible("close-message-popup-button"))
                yield return Click("close-message-popup-button");
            else if (IsVisible("message-popup"))
                yield return Click(_root.Q("message-popup-options")[0]);
            else if (IsVisible("phase-popup"))
                yield return Click("close-phase-popup-button");
            else
                yield return null;
        }
        Assert.That(IsVisible("card-choice"), Is.True);
        CardPiles piles = session.Table[session.Dialogs.ActiveCardSelection.Player];
        int discarded = piles.DiscardPile.Count;
        yield return Click(Tiles("card-choice-cards")[0]);
        yield return Click("card-choice-confirm");
        Assert.That(piles.DiscardPile.Count, Is.EqualTo(discarded + 1));
    }

    [UnityTest]
    public IEnumerator DecksAndHandsFitPhonesAndTablets(
        [Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "960x600")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        void Resize() => Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);

        new GameSettings().VirtualCards = true;
        yield return Load(GameScenes.Menu);
        SeatHeroes(Party.SeatCount);
        Resize();
        yield return Wait(5);
        yield return OpenDecks();
        yield return Wait(5);
        AssertFits("deck-back-button", "deck-heroes", "deck-hint", "deck-scroll", "deck-start-button");
        AssertFits("deck-count", "deck-missing", "deck-start-button");
        Assert.That(_root.Q("deck-scroll").worldBound.height, Is.GreaterThan(150), "Not even one card is visible.");

        yield return StartVirtualFight(Party.SeatCount);
        Resize();
        yield return Wait(5);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        yield return ReachAction(session);
        yield return TapHand(0);
        yield return Wait(5);
        AssertFits("hand-panel", "melee-shield-icon", "magic-shield-icon", "report-defeat-button", "settings-button");
        AssertFits("draw-pile", "discard-count", "hand-cards", "hand-minimize-button", "hand-actions", "hand-tab", "items-tab", "hand-title");
        AssertFits(_root.Query("hero-hand").ToList().Append(_root.Q("hand-panel")).ToArray());
        foreach (string name in new[] { "draw-pile", "discard-count", "hand-cards", "hand-minimize-button", "hand-actions", "hand-tab", "items-tab", "hand-title" })
            AssertInside(_root.Q("hand-panel"), _root.Q(name));
        foreach (CardView tile in Tiles("hand-cards"))
            Assert.That(tile.worldBound.yMax, Is.LessThanOrEqualTo(_root.Q("hand-cards").worldBound.yMax + 1));

        yield return Click("items-tab");
        yield return Wait(5);
        AssertInside(_root.Q("hand-panel"), _root.Q("hand-cards"));
        foreach (CardView tile in Items())
            Assert.That(tile.worldBound.yMax, Is.LessThanOrEqualTo(_root.Q("hand-cards").worldBound.yMax + 1));
        yield return Click("hand-tab");
        yield return Click(Tiles("hand-cards")[0]);
        yield return Wait(5);
        AssertOnScreen(_root.Q("card-popup-content"), "card-popup-content");
        AssertOnScreen(_root.Q("card-popup-close"), "card-popup-close");
        yield return Click("card-popup-close");

        session.Dialogs.BeginCardSelection(new CardSelection
        {
            Player = session.Players[0], Title = "Zurück auf den Nachziehstapel", Text = "Wählt.", Cards = session.Table.Seats[0].AllCards.ToList(),
            Maximum = 2
        });
        yield return Wait(5);
        AssertOnScreen(_root.Q("card-choice-title"), "card-choice-title");
        AssertOnScreen(_root.Q("card-choice-confirm"), "card-choice-confirm");
    }

    private static void AssertInside(VisualElement outer, VisualElement inner)
    {
        Rect a = outer.worldBound, b = inner.worldBound;
        Assert.That(b.xMin >= a.xMin - 1 && b.xMax <= a.xMax + 1 && b.yMin >= a.yMin - 1 && b.yMax <= a.yMax + 1, Is.True, $"{inner.name} {b} leaves {outer.name} {a}");
    }

    private List<CardView> Tiles(string name) => _root.Q(name).Query<CardView>().ToList();

    private IEnumerator OpenDecks()
    {
        yield return Click(_root.Q<BannerCard>("campaign-card"));
        yield return Click(_root.Q("boss-list").Q<BannerCard>());
        yield return Click("start-fight-button");
        Assert.That(IsVisible("deck-screen"), Is.True);
    }

    private static Party SeatHeroes(int count)
    {
        Party party = Object.FindAnyObjectByType<MenuHUD>()?.Party ?? new Party();
        for (int seat = party.Members.Count; seat < count; seat++)
        {
            party.SetHero(HeroCatalog.Heroes[seat % 4]);
            party.SetClass(HeroCatalog.Classes[seat % 4]);
            party.SetName($"Ein langer Na{seat}");
            party.TapSeat(seat);
        }
        return party;
    }

    // One device is the real menu, the other one only its connection to the lobby.
    [UnityTest]
    public IEnumerator PlayersOnTheirOwnDevicesOnlySeeTheirOwnCards()
    {
        var server = new FakeLobbyServer();
        LobbyRunner.Service = server.Connect("this device");
        IEnumerator WaitFor(System.Func<bool> isDone, OnlineLobby other = null)
        {
            for (float end = Time.realtimeSinceStartup + 10; Time.realtimeSinceStartup < end && !isDone();)
            {
                other?.Update(Time.realtimeSinceStartup);
                server.Step();
                yield return null;
            }
            Assert.That(isDone(), Is.True);
            yield return null;
        }

        yield return Click("group-button");
        yield return Click("new-group-button");
        yield return Click("group-online-button");
        Assert.That(IsVisible("lobby-screen"), Is.True);
        yield return WaitFor(() => LobbyRunner.Current.IsOpen);
        Assert.That(_root.Q<Label>("lobby-code").text, Is.EqualTo(LobbyRunner.Current.Code));
        Assert.That(new GroupStore().Active.lobbyCode, Is.EqualTo(LobbyRunner.Current.Code));

        yield return Click("lobby-table-button");
        yield return SeatHero("Lisa", "Elf", "Magier", 1);
        yield return WaitFor(() => LobbyRunner.Current.IsMine(1));
        yield return Click("table-next-button");
        Assert.That(IsVisible("lobby-screen"), Is.True);

        // Ben joins with printed cards, then changes his mind.
        OnlineLobby guest = OnlineLobby.Join(server.Connect("guest"), LobbyRunner.Current.Code);
        yield return WaitFor(() => guest.IsOpen, guest);
        guest.Send(LobbyEntryKind.Hero, new PartyMember { seat = 4, name = "Ben", hero = HeroType.Troll, heroClass = ClassType.Warrior });
        yield return WaitFor(() => _root.Q("lobby-heroes").childCount == 2, guest);

        yield return Click("lobby-deck-button");
        Assert.That(_root.Q("deck-heroes").childCount, Is.EqualTo(1), "Nobody changes the deck of the others.");
        yield return Click("deck-start-button");
        yield return Click("lobby-next-button");
        yield return Click(_root.Q<BannerCard>("campaign-card"));
        yield return Click(_root.Q("boss-list").Q<BannerCard>());
        yield return Click("start-fight-button");
        yield return WaitFor(() => LobbyRunner.OpenedFight > 0, guest);
        yield return WaitForScene(GameScenes.Fight);

        var manager = Object.FindAnyObjectByType<GameManager>();
        GameSession session = manager.Session;
        Player lisa = session.Players[0], ben = session.Players[1];
        Assert.That(manager.QrCodeReader, Is.Null, "Lisa needs no camera.");
        Assert.That(manager.Control.Controls(lisa), Is.True);
        Assert.That(manager.Control.Controls(ben), Is.False);
        Assert.That(IsVisible("open-lobby-button"), Is.True);
        AssertFits("settings-button", "open-lobby-button");

        // Both confirm until somebody has to be chosen.
        for (int i = 0; i < 30 && !session.Dialogs.IsStartPlayerSelectionActive; i++)
        {
            int step = LobbyRunner.Current.State.Fight.Moves.Count;
            Assert.That(manager.Control.Submit(FightMove.Of(session.Dialogs.HasActiveMessagePopup ? FightAction.DismissMessage : FightAction.DismissPhase)), Is.True);
            yield return WaitFor(() => LobbyRunner.Current.State.Fight.Moves.Count > step, guest);
        }
        int moves = LobbyRunner.Current.State.Fight.Moves.Count;
        guest.Send(LobbyEntryKind.Move, new FightMove { action = FightAction.ChoosePlayer, number = ben.PlayerNumber, step = moves, check = FightMove.GetCheck(session) });
        yield return WaitFor(() => session.CurrentPlayer == ben, guest);
        for (int i = 0; i < 30 && session.Dialogs.HasActiveMessagePopup; i++)
        {
            int step = LobbyRunner.Current.State.Fight.Moves.Count;
            manager.Control.Submit(FightMove.Of(FightAction.DismissMessage));
            yield return WaitFor(() => LobbyRunner.Current.State.Fight.Moves.Count > step, guest);
        }

        // It is Ben's turn, but the screen still shows the hand of Lisa.
        Assert.That(_root.Q<Label>("turn-title").text, Is.EqualTo("Ben ist am Zug."));
        Assert.That(IsVisible("hand-panel"), Is.True);
        Assert.That(_root.Q<Label>("hand-title").text, Does.StartWith("Lisa"));
        Assert.That(manager.Control.Submit(FightMove.Of(FightAction.SkipAction)), Is.False);
        Assert.That(((OnlineFight)manager.Control).IsOutOfStep, Is.False);

        // The way to the lobby and back to the same fight.
        yield return Click("open-lobby-button");
        yield return WaitForScene(GameScenes.Menu);
        Assert.That(IsVisible("lobby-screen"), Is.True);
        Assert.That(_root.Q<Button>("lobby-next-button").text, Is.EqualTo("Zum Kampf"));
        yield return Click("lobby-next-button");
        yield return WaitForScene(GameScenes.Fight);
        GameSession again = Object.FindAnyObjectByType<GameManager>().Session;
        Assert.That(FightMove.GetCheck(again), Is.EqualTo(FightMove.GetCheck(session)));
    }

    private IEnumerator StartVirtualFight(int heroes)
    {
        Party party = SeatHeroes(heroes);
        CardData[] cards = Resources.LoadAll<CardData>("Cards");
        GameScenes.OpenFight(new FightRequest
        {
            Party = party,
            HeroCards = new HeroCardRegistry(Resources.LoadAll<HeroCardData>("HeroCards")),
            Decks = party.Members.Select(member => (IReadOnlyList<CardData>)HeroDeck.Build(member, cards, 0)).ToList(),
            Boss = Resources.Load<BossData>("Bosses/00 Mr Puppet")
        });
        yield return null;
        yield return WaitForScene(GameScenes.Fight);
    }

    private IEnumerator ReachAction(GameSession session)
    {
        for (int i = 0; i < 200 && !session.CanScanCard; i++)
        {
            if (session.Dialogs.IsStartPlayerSelectionActive)
                yield return TapHero(0);
            else if (IsVisible("message-popup"))
                yield return Click("close-message-popup-button");
            else if (IsVisible("phase-popup") && IsVisible("close-phase-popup-button"))
                yield return Click("close-phase-popup-button");
            else
                yield return null;
        }
        Assert.That(session.CanScanCard, Is.True);
    }

    private IEnumerator TapHero(int index)
    {
        VisualElement hero = _root.Q("player-row")[index];
        using (var click = ClickEvent.GetPooled())
        {
            click.target = hero;
            hero.SendEvent(click);
        }
        yield return null;
    }

    private IEnumerator TapHand(int index) => Click(_root.Query("hero-hand").AtIndex(index));

    private void AssertFits(params string[] names) => AssertFits(names.Select(name => _root.Q(name)).ToArray());

    private void AssertFits(VisualElement[] elements)
    {
        string Describe(VisualElement element) => $"{element.name} {string.Join(".", element.GetClasses())} {element.worldBound}";
        foreach (VisualElement element in elements)
            AssertOnScreen(element, Describe(element));
        for (int i = 0; i < elements.Length; i++)
            for (int k = i + 1; k < elements.Length; k++)
                Assert.That(elements[i].worldBound.Overlaps(elements[k].worldBound), Is.False, $"{Describe(elements[i])} covers {Describe(elements[k])}");
    }

    private void AssertOnScreen(VisualElement element, string name)
    {
        Rect screen = _root.worldBound, area = element.worldBound;
        Assert.That(area.width > 0 && area.height > 0 && area.xMin >= -1 && area.xMax <= screen.width + 1 && area.yMin >= -1 && area.yMax <= screen.height + 1,
            Is.True, $"{name} {area} leaves the screen {screen}");
    }

    private IEnumerator OpenNewGroup()
    {
        yield return Click("group-button");
        yield return Click("new-group-button");
        Assert.That(IsVisible("group-screen"), Is.True);
    }

    private IEnumerator OpenTable()
    {
        yield return OpenNewGroup();
        yield return Click("group-table-button");
        Assert.That(IsVisible("table-screen"), Is.True);
    }

    private IEnumerator SeatHero(string name, string hero, string heroClass, int seat)
    {
        yield return Click("hero-card-button");
        yield return ChooseOption(hero);
        yield return Click("class-card-button");
        yield return ChooseOption(heroClass);
        _root.Q<TextField>("player-name-input").value = name;
        yield return null;
        yield return Click($"seat-{seat}");
    }

    private IEnumerator ChooseOption(string text) =>
        Click(_root.Q("menu-popup-options").Children().First(option => option.Q<Label>().text == text));

    private IEnumerator Scan(string code)
    {
        Object.FindAnyObjectByType<QRCodeReader>().Report(code);
        yield return null;
    }

    private IEnumerator WaitForScene(string scene)
    {
        for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != scene; i++)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(scene));
        yield return FindRoot();
    }

    private static IEnumerator Wait(int frames)
    {
        for (int i = 0; i < frames; i++)
            yield return null;
    }

    private bool IsVisible(string name) => _root.Q(name).resolvedStyle.display == DisplayStyle.Flex;

    private IEnumerator Click(string name) => Click(_root.Q(name));

    private static IEnumerator Click(VisualElement button)
    {
        Assert.That(button, Is.InstanceOf<Button>());
        using (var submit = NavigationSubmitEvent.GetPooled())
        {
            submit.target = button;
            button.SendEvent(submit);
        }
        yield return null;
        yield return null;
    }
}
