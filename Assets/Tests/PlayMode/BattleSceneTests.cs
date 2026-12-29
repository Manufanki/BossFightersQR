using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Plays the real battle scene through its HUD: Inspector references, UI names and the
// connection between buttons and rules.
public class BattleSceneTests
{
    private GameSession _session;
    private VisualElement _root;

    // The scene uses the real settings of this computer, so they are restored after each test.
    private bool _savedTracking;
    private int _savedHealth;

    [UnitySetUp]
    public IEnumerator LoadScene()
    {
        var settings = new GameSettings();
        _savedTracking = settings.TrackHeroes;
        _savedHealth = settings.GetStartHealth(1);
        settings.TrackHeroes = false;
        settings.SetStartHealth(1, Player.DefaultMaxHealth);

        FightRequest.Current = null;
        SceneManager.sceneLoaded += KeepCameraOff;
        yield return SceneManager.LoadSceneAsync("BattleSimulation");
        SceneManager.sceneLoaded -= KeepCameraOff;
        _session = Object.FindAnyObjectByType<GameManager>().Session;
        _root = null;
        Object.FindAnyObjectByType<PanelRenderer>().RegisterUIReloadCallback((renderer, root, version) => _root = root);
        for (int i = 0; i < 30 && _root == null; i++)
            yield return null;
        Assert.That(_root, Is.Not.Null, "The HUD was not loaded.");
    }

    [TearDown]
    public void RestoreSettings()
    {
        var settings = new GameSettings();
        settings.TrackHeroes = _savedTracking;
        settings.SetStartHealth(1, _savedHealth);
    }

    // Runs before Start, so the tests never switch on the webcam.
    private static void KeepCameraOff(Scene scene, LoadSceneMode mode) =>
        Object.FindAnyObjectByType<QRCodeReader>().enabled = false;

    [UnityTest]
    public IEnumerator AFightCanBePlayedToVictoryThroughTheHud()
    {
        Assert.That(_root.Q<Label>("boss-name").text, Is.EqualTo(_session.Boss.BossName));
        Assert.That(_root.Q<Label>("hp-label").text, Is.EqualTo("50"));
        CardData attack = Resources.LoadAll<CardData>("Cards").First(card =>
            card.effects.Count == 1 && card.effects[0] is AttackCardEffect a && a.damageType == DamageType.Melee);

        for (int i = 0; i < 2000 && !_session.IsGameOver; i++)
        {
            string state = $"Round {_session.Round}, {_session.CurrentPhase}";
            Assert.That(new[] { "turn-banner", "phase-popup" }.Count(IsVisible), Is.LessThan(2), $"{state}: two banners overlap.");
            Assert.That(new[] { "turn-banner", "message-popup" }.Count(IsVisible), Is.LessThan(2), $"{state}: two banners overlap.");
            if (_session.CurrentPhase != GamePhase.Action)
                Assert.That(_root.Q(className: "hero--active"), Is.Null, $"{state}: a hero still looks active.");

            if (IsVisible("message-popup"))
                Click(_root.Q<Button>("close-message-popup-button"));
            else if (_session.Dialogs.IsSelectingPlayer)
                Click(_root.Q("player-row")[0]);
            else if (IsVisible("phase-popup"))
                Click(_root.Q<Button>("close-phase-popup-button"));
            else if (_session.CanScanCard)
                Assert.That(_session.UseCardByQrId(attack.qrId), Is.True);
            yield return null;
        }

        Assert.That(_session.Outcome, Is.EqualTo(GameOutcome.Victory));
        Assert.That(_root.Q<Label>("hp-label").text, Is.EqualTo("0"));
        Assert.That(IsVisible("message-popup"), Is.True);
        Assert.That(IsVisible("turn-banner"), Is.False);

        Click(_root.Q<Button>("close-message-popup-button"));
        yield return null;
        Assert.That(_root.Q<Label>("turn-title").text, Does.StartWith("Sieg"));
        Assert.That(IsVisible("turn-banner") && IsVisible("back-to-menu-button"), Is.True);
    }

    [UnityTest]
    public IEnumerator DefeatNeedsAConfirmation()
    {
        Button button = _root.Q<Button>("report-defeat-button");
        Click(button);
        yield return null;
        Assert.That(_session.IsGameOver, Is.False);
        Click(button);
        yield return null;
        Assert.That(_session.Outcome, Is.EqualTo(GameOutcome.Defeat));
        Assert.That(IsVisible("report-defeat-button"), Is.False);
    }

    [UnityTest]
    public IEnumerator TheHudSurvivesBeingDisabled()
    {
        var hud = Object.FindAnyObjectByType<GameHUD>();
        hud.enabled = false;
        yield return null;
        hud.enabled = true;
        yield return null;

        Assert.That(_root.Q("player-row").childCount, Is.EqualTo(_session.Players.Count));
        Assert.That(IsVisible("phase-popup"), Is.EqualTo(_session.Dialogs.HasActivePhasePopup));
        Click(_root.Q<Button>("close-phase-popup-button"));
        for (int i = 0; i < 5; i++)
            yield return null;
        Assert.That(_session.CurrentPhase, Is.EqualTo(GamePhase.Shield), "One click must advance exactly one phase.");
    }

    [UnityTest]
    public IEnumerator HeroTrackingCanBeSwitchedOnInTheSettings()
    {
        Player player = _session.Players[0];
        Button vitals = _root.Q<Button>("hero-vitals");
        Assert.That(IsVisible("settings-popup"), Is.False);
        Assert.That(IsVisible("hero-vitals"), Is.False);

        Click(_root.Q<Button>("settings-button"));
        yield return null;
        Assert.That(IsVisible("settings-popup"), Is.True);
        Assert.That(IsVisible("start-health-section"), Is.False);

        Click(_root.Q<Button>("track-automatic-button"));
        yield return null;
        Assert.That(_session.Heroes.IsAutomatic, Is.True);
        Assert.That(IsVisible("start-health-section"), Is.True);
        Click(_root.Q("start-health-rows").Q<Button>("stepper-plus"));
        Click(_root.Q<Button>("close-settings-button"));
        yield return null;
        Assert.That(IsVisible("settings-popup"), Is.False);
        Assert.That(vitals.text, Is.EqualTo("25 / 25"));

        Click(vitals);
        yield return null;
        Assert.That(IsVisible("hero-editor-popup"), Is.True);
        Click(_root.Q("health-stepper").Q<Button>("stepper-minus"));
        Click(_root.Q("poison-stepper").Q<Button>("stepper-plus"));
        Click(_root.Q<Button>("close-hero-editor-button"));
        yield return null;
        Assert.That(IsVisible("hero-editor-popup"), Is.False);
        Assert.That(player.Health, Is.EqualTo(24));
        Assert.That(vitals.text, Is.EqualTo("24 / 25\nGift 1"));

        Click(_root.Q<Button>("track-manual-button"));
        yield return null;
        Assert.That(IsVisible("hero-vitals"), Is.False);
    }

    // Common and small phones and a tablet, in both orientations.
    [UnityTest]
    public IEnumerator TheHudFitsPhonesAndTablets(
        [Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "960x600")] string size, [Values] bool trackHeroes)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<GameManager>().Settings.TrackHeroes = trackHeroes;
        var texture = new RenderTexture(parts[0], parts[1], 24);
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = texture;
        for (int i = 0; i < 5; i++)
            yield return null;

        Click(_root.Q<Button>("close-phase-popup-button"));
        for (int i = 0; i < 5; i++)
            yield return null;

        Rect screen = _root.worldBound;
        string[] names = { "camera-panel", "melee-shield-icon", "magic-shield-icon", "hero", "round-panel", "report-defeat-button", "boss-health", "settings-button" };
        foreach (string name in names)
        {
            Rect area = _root.Q(name).worldBound;
            Assert.That(area.xMin >= -1 && area.xMax <= screen.width + 1 && area.yMin >= -1 && area.yMax <= screen.height + 1,
                Is.True, $"{name} {area} leaves the screen {screen}");
        }
        for (int i = 0; i < names.Length; i++)
            for (int k = i + 1; k < names.Length; k++)
                Assert.That(_root.Q(names[i]).worldBound.Overlaps(_root.Q(names[k]).worldBound), Is.False, $"{names[i]} covers {names[k]}");

        // The windows must stay on the screen including their close buttons.
        foreach ((string open, string close) in new[] { ("settings-button", "close-settings-button"), ("hero-vitals", "close-hero-editor-button") })
        {
            if (!trackHeroes && open == "hero-vitals")
                continue;

            Click(_root.Q<Button>(open));
            for (int i = 0; i < 5; i++)
                yield return null;
            VisualElement button = _root.Q(close);
            foreach (Rect area in new[] { button.worldBound, button.parent.worldBound })
                Assert.That(area.xMin >= -1 && area.xMax <= screen.width + 1 && area.yMin >= -1 && area.yMax <= screen.height + 1,
                    Is.True, $"{close} {area} leaves the screen {screen}");
            Click((Button)button);
        }
    }

    private bool IsVisible(string name) => _root.Q(name).resolvedStyle.display == DisplayStyle.Flex;

    private static void Click(VisualElement element)
    {
        if (element is Button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = element;
            element.SendEvent(submit);
            return;
        }

        using var click = ClickEvent.GetPooled();
        click.target = element;
        element.SendEvent(click);
    }
}
