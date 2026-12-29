using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Walks through the real menu scene up to the fight.
public class MenuSceneTests
{
    private static readonly string[] SavedKeys = { "LastParty", "HeroCards", "Progress.NewBoss" };

    private VisualElement _root;
    private string _savedParty;
    private string _savedCards;
    private int _savedProgress;

    // The scene uses the real data of this computer, so it is restored after each test.
    [UnitySetUp]
    public IEnumerator LoadMenu()
    {
        _savedParty = PlayerPrefs.GetString(SavedKeys[0], null);
        _savedCards = PlayerPrefs.GetString(SavedKeys[1], null);
        _savedProgress = PlayerPrefs.GetInt(SavedKeys[2], 0);
        foreach (string key in SavedKeys)
            PlayerPrefs.DeleteKey(key);
        FightRequest.Current = null;
        SceneManager.sceneLoaded += KeepCameraOff;
        yield return Load(GameScenes.Menu);
    }

    [TearDown]
    public void Restore()
    {
        SceneManager.sceneLoaded -= KeepCameraOff;
        FightRequest.Current = null;
        foreach (string key in SavedKeys)
            PlayerPrefs.DeleteKey(key);
        if (!string.IsNullOrEmpty(_savedParty))
            PlayerPrefs.SetString(SavedKeys[0], _savedParty);
        if (!string.IsNullOrEmpty(_savedCards))
            PlayerPrefs.SetString(SavedKeys[1], _savedCards);
        if (_savedProgress > 0)
            PlayerPrefs.SetInt(SavedKeys[2], _savedProgress);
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

    [UnityTest]
    public IEnumerator FromTheTableToTheFightAndBack()
    {
        yield return SeatHero("Lisa", "Elf", "Magier", 1);
        yield return SeatHero("Ben", "Troll", "Krieger", 4);
        yield return Click("table-next-button");
        Assert.That(IsVisible("overview-screen"), Is.True);

        yield return Click(_root.Q("overview-list").Q<BannerCard>());
        Assert.That(IsVisible("boss-list-screen"), Is.True);
        yield return Click(_root.Q("boss-list").Q<BannerCard>());
        Assert.That(IsVisible("boss-info-screen"), Is.True);

        Label health = _root.Q<Label>("boss-info-health");
        Assert.That(health.text, Is.EqualTo("50"));
        Assert.That(_root.Q<Label>("boss-info-enrage-round").text, Is.EqualTo("5"));
        Assert.That(_root.Q("boss-info-status-effects").childCount, Is.EqualTo(1));
        yield return Click("difficulty-beginner");
        Assert.That(health.text, Is.EqualTo("40"));
        yield return Click("difficulty-insane");
        Assert.That(health.text, Is.EqualTo("75"));

        yield return Click("start-fight-button");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        Assert.That(session.Boss.MaxHP, Is.EqualTo(75));
        Assert.That(session.Players.Select(player => (player.DisplayName, player.HeroType, player.ClassType)), Is.EqualTo(new[]
        {
            ("Lisa", HeroType.Elf, ClassType.Mage), ("Ben", HeroType.Troll, ClassType.Warrior)
        }));

        session.Boss.TakeDamage(75, DamageType.True);
        Assert.That(session.Outcome, Is.EqualTo(GameOutcome.Victory));
        yield return null;
        yield return Click("close-message-popup-button");
        Assert.That(IsVisible("back-to-menu-button"), Is.True);
        yield return Click("back-to-menu-button");
        yield return WaitForScene(GameScenes.Menu);
        Assert.That(IsVisible("boss-list-screen"), Is.True);
        Assert.That(_root.Q<Label>("boss-list-stars").text, Is.EqualTo("1"));
    }

    [UnityTest]
    public IEnumerator UnknownCardsAreLearnedByAskingOnce()
    {
        var reader = Object.FindAnyObjectByType<QRCodeReader>();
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
        HeroCardData[] cards = Resources.LoadAll<HeroCardData>("HeroCards");
        yield return Scan(cards.First(card => card.heroType == HeroType.Troll).qrId);
        yield return Scan(cards.First(card => card.classType == ClassType.Druid).qrId);

        PartyMember draft = Object.FindAnyObjectByType<MenuHUD>().Party.Draft;
        Assert.That((draft.hero, draft.heroClass), Is.EqualTo((HeroType.Troll, ClassType.Druid)));
        Assert.That(IsVisible("menu-popup"), Is.False);
    }

    [UnityTest]
    public IEnumerator PlayingCardsAreNotAcceptedAtTheTable()
    {
        yield return Scan(Resources.LoadAll<CardData>("Cards").First().qrId);
        Assert.That(_root.Q<Label>("menu-popup-title").text, Is.EqualTo("Falsche Karte"));
        Assert.That(Object.FindAnyObjectByType<MenuHUD>().Party.Draft.IsEmpty, Is.True);
    }

    [UnityTest]
    public IEnumerator TheMenuFitsPhonesAndTablets(
        [Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "960x600")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return SeatHero("Lisa", "Elf", "Magier", 0);
        yield return Wait(5);

        AssertFits(Enumerable.Range(0, Party.SeatCount).Select(seat => $"seat-{seat}")
            .Concat(new[] { "camera-panel", "player-name-input", "table-next-button", "table-hint" }).ToArray());

        yield return Click("table-next-button");
        yield return Click(_root.Q("overview-list").Q<BannerCard>());
        yield return Click(_root.Q("boss-list").Q<BannerCard>());
        yield return Wait(5);
        AssertFits("boss-info-back-button", "boss-info-name", "boss-info-health", "legend-ribbon", "legend-panel", "tips-ribbon",
            "abilities-ribbon", "difficulty-beginner", "difficulty-insane", "start-fight-button");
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
        GameScenes.OpenFight(new FightRequest { Party = party, Boss = Resources.Load<BossData>("Bosses/NewBoss") });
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

        // Every hero on their own, because the container of the heroes covers the whole screen.
        AssertFits(_root.Q("player-row").Children().Concat(new[] { "camera-panel", "melee-shield-icon", "magic-shield-icon",
            "round-panel", "report-defeat-button", "boss-health", "settings-button" }.Select(name => _root.Q(name))).ToArray());
    }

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
