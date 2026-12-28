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

    [UnitySetUp]
    public IEnumerator LoadScene()
    {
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

    // Runs before Start, so the tests never switch on the webcam.
    private static void KeepCameraOff(Scene scene, LoadSceneMode mode) =>
        Object.FindAnyObjectByType<QRCodeReader>().enabled = false;

    [UnityTest]
    public IEnumerator AFightCanBePlayedToVictoryThroughTheHud()
    {
        Assert.That(_root.Q<Label>("boss-name").text, Is.EqualTo(_session.Boss.BossName));
        Assert.That(_root.Q<Label>("hp-label").text, Is.EqualTo("50 / 50"));
        CardData attack = Resources.LoadAll<CardData>("Cards").First(card =>
            card.effects.Count == 1 && card.effects[0] is AttackCardEffect a && a.damageType == DamageType.Melee);

        for (int i = 0; i < 2000 && !_session.IsGameOver; i++)
        {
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
        Assert.That(_root.Q<Label>("hp-label").text, Is.EqualTo("0 / 50"));
        Assert.That(_root.Q<Label>("round-label").text, Does.StartWith("Victory"));
        Assert.That(IsVisible("message-popup"), Is.True);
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

    // Common and small phones and a tablet, in both orientations.
    [UnityTest]
    public IEnumerator TheHudFitsPhonesAndTablets(
        [Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "960x600")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        var texture = new RenderTexture(parts[0], parts[1], 24);
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = texture;
        for (int i = 0; i < 5; i++)
            yield return null;

        Click(_root.Q<Button>("close-phase-popup-button"));
        for (int i = 0; i < 5; i++)
            yield return null;

        Rect screen = _root.worldBound;
        string[] names = { "camera-panel", "melee-shield-icon", "magic-shield-icon", "player-row", "round-label", "report-defeat-button", "hp-label" };
        foreach (string name in names)
        {
            Rect area = _root.Q(name).worldBound;
            Assert.That(area.xMin >= -1 && area.xMax <= screen.width + 1 && area.yMin >= -1 && area.yMax <= screen.height + 1,
                Is.True, $"{name} {area} leaves the screen {screen}");
        }
        for (int i = 0; i < names.Length; i++)
            for (int k = i + 1; k < names.Length; k++)
                Assert.That(_root.Q(names[i]).worldBound.Overlaps(_root.Q(names[k]).worldBound), Is.False, $"{names[i]} covers {names[k]}");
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
