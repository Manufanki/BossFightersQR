using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The displays of the bosses on the real fight screen: they follow the fight and fit every device.
public class BossWidgetSceneTests
{
    protected GameSession Session { get; private set; }
    protected VisualElement Root { get; private set; }

    protected System.Action<BossData> Prepare { get; set; }

    [TearDown]
    public void ForgetRequest() => FightRequest.Current = null;

    private static void KeepCameraOff(Scene scene, LoadSceneMode mode) =>
        Object.FindAnyObjectByType<QRCodeReader>().enabled = false;

    protected IEnumerator Open(string boss, string size)
    {
        var party = new Party();
        // Every seat is taken, so the screen is as full as it gets.
        party.Load(Enumerable.Range(0, Party.SeatCount).Select(seat => new PartyMember { seat = seat, name = $"Held {seat + 1}", hero = HeroType.Elf, heroClass = ClassType.Mage }));
        // A copy, which a test may change before the fight.
        BossData data = Object.Instantiate(Resources.Load<BossData>($"Bosses/{boss}"));
        Prepare?.Invoke(data);
        Prepare = null;
        FightRequest.Current = new FightRequest { Party = party, Boss = data, Difficulty = Difficulty.Advanced };
        SceneManager.sceneLoaded += KeepCameraOff;
        yield return SceneManager.LoadSceneAsync("BattleSimulation");
        SceneManager.sceneLoaded -= KeepCameraOff;
        Session = Object.FindAnyObjectByType<GameManager>().Session;
        Root = null;
        var panel = Object.FindAnyObjectByType<PanelRenderer>();
        panel.RegisterUIReloadCallback((renderer, root, version) => Root = root);
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        panel.panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        for (int i = 0; i < 30 && Root == null; i++)
            yield return null;
        Session.DismissPhasePopup();
        yield return Wait();
    }

    protected static IEnumerator Wait()
    {
        for (int i = 0; i < 5; i++)
            yield return null;
    }

    private bool IsShown(string name) => Root.Q(name)?.resolvedStyle.display == DisplayStyle.Flex;
    private string[] ChipTexts => Root.Query<Label>(className: "boss-chip-label").ToList().Select(label => label.text).ToArray();

    [UnityTest]
    public IEnumerator TheStepsOfTheGiantLightUp()
    {
        yield return Open("04 Der Steinriese", "390x844");
        Session.Boss.SetVariable("Steinling", 3);
        yield return Wait();
        Assert.That(Root.Query(className: "widget-step").ToList().Count, Is.EqualTo(10));
        Assert.That(Root.Query(className: "widget-step--reached").ToList().Count, Is.EqualTo(3));
        Assert.That(Root.Q<Label>(className: "boss-widget-hint").text, Is.EqualTo("Nächster Blitz: 4 Schaden"));
        Assert.That(ChipTexts, Is.Empty, "The variable is not listed twice.");
    }

    [UnityTest]
    public IEnumerator TheHeadsOfTheOgreTakeTurns()
    {
        yield return Open("05 Der dreiköpfige Oger", "390x844");
        VisualElement[] heads = Root.Query(className: "widget-part").ToList().ToArray();
        Assert.That(heads.Select(head => head.ClassListContains("widget-part--active")), Is.EqualTo(new[] { true, false, false }));
        Session.Boss.SetPartHealth(Session.Boss.GetPart("Kopf Sapper"), 0);
        yield return Wait();
        Assert.That(heads[0].ClassListContains("widget-part--defeated"), Is.True);
        Assert.That(Root.Q<Label>(className: "boss-widget-hint").text, Does.StartWith("Betäubt"));
        Assert.That(ChipTexts, Is.Empty);
    }

    [UnityTest]
    public IEnumerator TheDragonShowsItsFlightAndThenItsStart()
    {
        yield return Open("03 Der Ätherdrache", "390x844");
        Assert.That((IsShown("boss-widget-bar"), IsShown("boss-widget-countdown")), Is.EqualTo((true, false)));
        Session.Boss.EnterForm("Am Boden");
        Session.Boss.SetVariable("Startet in", 5);
        yield return Wait();
        Assert.That((IsShown("boss-widget-bar"), IsShown("boss-widget-countdown")), Is.EqualTo((false, true)));
    }

    // Without a display of its own, a part stays in the list.
    [UnityTest]
    public IEnumerator OtherBossesListTheirParts()
    {
        yield return Open("07 Magmaros", "390x844");
        foreach (BossPart part in Session.Boss.Parts)
            Session.Boss.SetPartHealth(part, part.MaxHealth);
        yield return Wait();
        Assert.That(ChipTexts.Length, Is.EqualTo(Session.Boss.Parts.Count));
    }

    [UnityTest]
    public IEnumerator DisplaysFitPhonesAndTablets(
        [Values("03 Der Ätherdrache", "04 Der Steinriese", "05 Der dreiköpfige Oger")] string boss,
        [Values("390x844", "360x640", "640x360", "844x390", "768x1024", "1024x768")] string size)
    {
        yield return Open(boss, size);
        yield return CheckLayout($"{boss} {size}");
        if (boss.StartsWith("03"))
        {
            Session.Boss.EnterForm("Am Boden");
            Session.Boss.SetVariable("Startet in", 5);
            Session.Boss.AddPoisonTokens(3);
            yield return CheckLayout($"{boss} {size} on the ground");
        }
    }

    // As much as the rules for a boss allow.
    [UnityTest]
    public IEnumerator AFullScreenOfDisplaysFits([Values("390x844", "360x640", "640x360", "844x390", "768x1024", "1024x768")] string size)
    {
        var rounds = new BossEffectValue { mode = BossEffectValue.Mode.CurrentRound };
        Prepare = boss =>
        {
            boss.widgets.Add(new BossBarWidget { title = "Zorn", symbol = BossWidgetSymbol.Fire, hint = "Bei 10 greift er sofort an", value = rounds, max = 10 });
            boss.widgets.Add(new BossCountdownWidget { title = "Ausbruch in", symbol = BossWidgetSymbol.Time, hint = "Runden", value = rounds });
            Assert.That(boss.FindProblems(), Is.Empty);
        };
        yield return Open("04 Der Steinriese", size);
        yield return CheckLayout(size);
        Assert.That(Root.Query(className: "boss-widget").ToList().Count, Is.EqualTo(3));
    }

    private IEnumerator CheckLayout(string name)
    {
        yield return Wait();
        string[] others = { "boss-health-bar", "camera-panel", "melee-shield-icon", "magic-shield-icon", "hero", "hero-hand", "round-panel", "boss-health", "boss-poison", "report-defeat-button", "settings-button" };
        VisualElement[] widgets = Root.Query(className: "boss-widget").ToList().Where(widget => widget.resolvedStyle.display == DisplayStyle.Flex).ToArray();
        Assert.That(widgets, Is.Not.Empty);
        Rect screen = Root.worldBound;
        foreach (VisualElement widget in widgets)
        {
            Rect area = widget.worldBound;
            Assert.That(area.width > 40 && area.xMin >= 0 && area.yMin >= 0 && area.xMax <= screen.width && area.yMax <= screen.height, Is.True, $"{name}: {widget.name} {area} leaves {screen}");
            foreach (string other in others)
                foreach (VisualElement element in Root.Query(other).ToList().Where(element => element.resolvedStyle.display == DisplayStyle.Flex))
                    Assert.That(area.Overlaps(element.worldBound), Is.False, $"{name}: {widget.name} {area} covers {other} {element.worldBound}");
        }
    }
}
