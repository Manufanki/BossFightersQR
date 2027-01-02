using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Builds bosses in the real menu scene. Uploading them is in CommunityTests.cs,
// cards are in CardEditorTests.cs and CardLibraryTests.cs, campaigns in CampaignTests.cs.
public partial class BossEditorSceneTests
{
    private static string Folder => Path.Combine(Application.persistentDataPath, "Bosses");
    private static string CardFolder => Path.Combine(Application.persistentDataPath, "Cards");
    private static string CampaignFolder => Path.Combine(Application.persistentDataPath, "Campaigns");
    private static string LibraryFolder => Path.Combine(Application.persistentDataPath, "CardLibrary");
    private static string[] Folders => new[] { Folder, CardFolder, CampaignFolder, LibraryFolder };
    private static string GetSavedFolder(string folder) => folder + ".saved-by-test";

    private VisualElement _root;
    private string _groups;
    private string _progress;
    private string _missingCards;
    private bool _usedVirtualCards;

    // The scene uses the real bosses and groups of this computer, so they are put aside.
    [UnitySetUp]
    public IEnumerator LoadMenu()
    {
        foreach (string folder in Folders)
            if (Directory.Exists(folder) && !Directory.Exists(GetSavedFolder(folder)))
                Directory.Move(folder, GetSavedFolder(folder));
        _groups = PlayerPrefs.GetString("Groups", string.Empty);
        PlayerPrefs.DeleteKey("Groups");
        _progress = PlayerPrefs.GetString(CampaignProgressStore.Key, string.Empty);
        PlayerPrefs.DeleteKey(CampaignProgressStore.Key);
        _missingCards = PlayerPrefs.GetString(CardCollection.Key, string.Empty);
        PlayerPrefs.DeleteKey(CardCollection.Key);
        _usedVirtualCards = new GameSettings().VirtualCards;
        new GameSettings().VirtualCards = false;
        FightRequest.Current = null;
        SceneManager.sceneLoaded += KeepCameraOff;
        yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
        yield return FindRoot();
    }

    [UnityTearDown]
    public IEnumerator Restore()
    {
        // The editor saves once more when it closes.
        if (Object.FindAnyObjectByType<MenuHUD>() is MenuHUD menu)
            Object.Destroy(menu.gameObject);
        yield return null;
        SceneManager.sceneLoaded -= KeepCameraOff;
        FightRequest.Current = null;
        if (_groups.Length > 0)
            PlayerPrefs.SetString("Groups", _groups);
        else
            PlayerPrefs.DeleteKey("Groups");
        if (_progress.Length > 0)
            PlayerPrefs.SetString(CampaignProgressStore.Key, _progress);
        else
            PlayerPrefs.DeleteKey(CampaignProgressStore.Key);
        if (_missingCards.Length > 0)
            PlayerPrefs.SetString(CardCollection.Key, _missingCards);
        else
            PlayerPrefs.DeleteKey(CardCollection.Key);
        new GameSettings().VirtualCards = _usedVirtualCards;
        foreach (string folder in Folders)
        {
            Directory.Delete(folder, true);
            if (Directory.Exists(GetSavedFolder(folder)))
                Directory.Move(GetSavedFolder(folder), folder);
        }
    }

    private static void KeepCameraOff(Scene scene, LoadSceneMode mode) => Object.FindAnyObjectByType<QRCodeReader>().enabled = false;

    private IEnumerator FindRoot()
    {
        _root = null;
        PanelRenderer.UIReloadCallback remember = (_, root) => _root = root;
        var renderer = Object.FindAnyObjectByType<PanelRenderer>();
        renderer.RegisterUIReloadCallback(remember);
        for (int i = 0; i < 120 && _root == null; i++)
            yield return null;
        renderer.UnregisterUIReloadCallback(remember);
        Assert.That(_root, Is.Not.Null);
        yield return null;
    }

    private static CustomBoss Saved => new BossStore().Bosses.Single();

    [UnityTest]
    public IEnumerator AnEmptyBossGetsAVariableAndAReaction()
    {
        yield return OpenNew("Leer anfangen");
        Assert.That(IsVisible("boss-editor-screen"), Is.True);
        _root.Q("boss-name-input").Q<TextField>().value = "Kralle";

        yield return Click("editor-tab-fight");
        yield return Click("add-variables");
        Commit("editor-name-input", "Zorn");
        yield return Wait(2);

        yield return Click("editor-tab-reactions");
        yield return Click("add-reaction");
        yield return Pick("Neu bauen");
        yield return Pick("Boss wird getroffen");
        yield return Click("add-wirkung");
        yield return Pick("Variable ändern");
        yield return Click(_root.Query<Button>("chip-variable").First());
        yield return Pick("Zorn");
        yield return Click("add-wirkung");
        yield return Pick("Schaden");
        yield return Click(_root.Query<Button>("chip-damage").First());
        // From a fixed number to the variable.
        yield return Click(_root.Q("editor-sheet-content").Q<Button>(className: "ed-choice"));
        yield return Pick("Variable");
        yield return Pick("Zorn");
        yield return Click("editor-sheet-close");
        yield return WaitUntilSaved();

        BossData boss = Saved.Data;
        Assert.That(boss.bossName, Is.EqualTo("Kralle"));
        Assert.That(boss.variables.Single().name, Is.EqualTo("Zorn"));
        BossTrigger trigger = boss.modularTriggers.Single();
        Assert.That(trigger, Is.InstanceOf<BossHitReactionTrigger>());
        Assert.That(((BossVariableEffect)trigger.effects[0]).variable, Is.EqualTo("Zorn"));
        BossEffectValue damage = ((BossDamagePlayersEffect)trigger.effects[1]).damage;
        Assert.That((damage.mode, damage.name), Is.EqualTo((BossEffectValue.Mode.Variable, "Zorn")));
        Assert.That(BossCheck.Run(boss), Is.Empty);

        yield return Click("editor-undo-button");
        Assert.That(Saved.Data.modularTriggers.Sum(saved => saved.effects.Count), Is.LessThan(2));
    }

    [UnityTest]
    public IEnumerator RenamingAVariableChangesEveryUse()
    {
        yield return OpenTemplate("Der Steinriese");
        yield return Click("editor-tab-fight");
        yield return Click(FindItem("Steinling"));
        Commit("editor-name-input", "Kiesel");
        yield return WaitUntilSaved();
        BossData boss = Saved.Data;
        Assert.That(boss.FindVariable("Kiesel"), Is.Not.Null);
        Assert.That(BossCheck.Run(boss), Is.Empty);
        Assert.That(BossLinks.FindUses(boss, BossLink.Variable, "Steinling"), Is.Empty);
    }

    [UnityTest]
    public IEnumerator EveryPageShowsEveryBoss()
    {
        foreach (BossData boss in Resources.LoadAll<BossData>("Bosses").Where(boss => boss.attacks.Count > 0))
        {
            yield return OpenTemplate(boss.bossName);
            foreach (string tab in new[] { "general", "fight", "reactions", "displays", "analysis" })
            {
                yield return Click($"editor-tab-{tab}");
                int items = _root.Q("editor-list").Query<Button>("editor-item").ToList().Count;
                for (int i = 0; i < items; i++)
                    yield return Click(_root.Q("editor-list").Query<Button>("editor-item").AtIndex(i));
                yield return WaitSeconds(0.15f);
            }
            Assert.That(_root.Query<Button>("editor-problem").ToList().Select(button => button.text), Is.Empty, boss.bossName);
            // Looking at a boss changes nothing.
            yield return Click("editor-back-button");
            CustomBoss saved = Saved;
            BossData expected = Object.Instantiate(boss);
            expected.bossName = saved.Data.bossName;
            Assert.That(BossFormat.Write(saved.Data), Is.EqualTo(BossFormat.Write(expected)), boss.bossName);
            yield return Click(_root.Query<Button>("my-boss-delete").First());
            yield return Click("editor-sheet-yes");
        }
    }

    [UnityTest]
    public IEnumerator TheReactionIsShownInTheRealFight()
    {
        yield return OpenTemplate("Der Steinriese");
        yield return Click("editor-tab-reactions");
        if (_root.Q("editor-preview").resolvedStyle.display == DisplayStyle.None)
            yield return Click("editor-eye-button");
        yield return WaitSeconds(0.5f);
        GameSession session = Object.FindAnyObjectByType<FightPreview>().Session;
        BossTrigger first = Saved.Data.modularTriggers[0];
        Assert.That(session, Is.Not.Null);
        Assert.That(session.Dialogs.ActiveMessageTitle, Is.EqualTo(first.triggerName));
        yield return Click("preview-try");
        Assert.That(session.Dialogs.ActiveMessageTitle == first.triggerName && session.Dialogs.HasActiveMessagePopup, Is.False);
        yield return Click("editor-tab-general");
        Assert.That(Object.FindAnyObjectByType<FightPreview>(), Is.Null, "The preview still draws.");
    }

    [UnityTest]
    public IEnumerator AnUploadedPictureIsCutForTheGame()
    {
        yield return OpenNew("Leer anfangen");
        var picture = new Texture2D(300, 400);
        ImagePicker.Offer(picture.EncodeToPNG());
        yield return null;
        var store = new BossStore();
        CustomBoss boss = store.Bosses.Single();
        boss.Pictures.Add(new BossPicture { file = store.AddPicture(boss, ImagePicker.Take()) });
        using var pictures = new BossPictures(store, _ => null);
        pictures.Apply(boss);
        Assert.That((boss.Data.fightPicture.width, boss.Data.fightPicture.height), Is.EqualTo((800, 1600)));
        Assert.That((boss.Data.banner.width, boss.Data.banner.height), Is.EqualTo((1000, 400)));
    }

    [UnityTest]
    public IEnumerator ARandomBossIsReadyToFight()
    {
        yield return OpenNew("Zufälliger Boss");
        yield return Click("invent-boss-button");
        for (float end = Time.realtimeSinceStartup + 60; !IsVisible("boss-editor-screen") && Time.realtimeSinceStartup < end;)
            yield return null;
        Assert.That(IsVisible("boss-editor-screen"), Is.True);
        Assert.That(BossCheck.Run(Saved.Data), Is.Empty);
    }

    [UnityTest]
    public IEnumerator ATrialLeadsBackToTheEditor()
    {
        yield return OpenNew("Leer anfangen");
        yield return Click("editor-trial-button");
        yield return Pick("Fortgeschrittene");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        Assert.That((session.Boss.BossName, session.Players.Count, session.Table != null), Is.EqualTo(("Neuer Boss", 2, true)));
        session.Boss.LoseHP(999);
        yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
        yield return FindRoot();
        Assert.That(IsVisible("boss-editor-screen"), Is.True);
        Assert.That(new GroupStore().Groups, Is.Empty);
    }

    [UnityTest]
    public IEnumerator ABossWithMistakesCannotFight()
    {
        yield return OpenNew("Leer anfangen");
        yield return Click("editor-tab-fight");
        yield return Click(FindItem("Hieb"));
        yield return Click("editor-delete");
        yield return Click("editor-trial-button");
        Assert.That(_root.Q<Label>("editor-sheet-title").text, Is.EqualTo("Noch nicht bereit"));
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(GameScenes.Menu));
    }

    [UnityTest]
    public IEnumerator TheEditorFitsPhonesAndTablets([Values("390x844", "360x640", "844x390", "640x360", "768x1024", "1024x768", "1280x720")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return OpenTemplate("Der Steinriese");
        foreach (string tab in new[] { "general", "fight", "reactions", "displays", "analysis" })
        {
            yield return Click($"editor-tab-{tab}");
            yield return Wait(4);
            AssertOnScreen("editor-back-button", "editor-name", "editor-undo-button", "editor-redo-button", "editor-trial-button");
            AssertOnScreen(new[] { "general", "fight", "reactions", "displays", "analysis" }.Select(name => $"editor-tab-{name}").ToArray());
            if (_root.Q("editor-list").Q<Button>("editor-item") is Button item)
                yield return Click(item);
            yield return Wait(4);
            Rect form = _root.Q("editor-form").worldBound;
            Assert.That(form.width, Is.GreaterThan(200), $"The inputs of {tab} have no room.");
            foreach (VisualElement row in _root.Q("editor-form").Query(className: "ed-row").ToList().Concat(_root.Q("editor-form").Query(className: "ed-block").ToList()))
                foreach (VisualElement child in row.Children().Where(child => child.resolvedStyle.display == DisplayStyle.Flex))
                    Assert.That(child.worldBound.xMax, Is.LessThanOrEqualTo(form.xMax + 1), $"{tab}: {child.name} {child.GetType().Name} in {row.Q<Label>()?.text} is cut off.");
        }
    }

    private void AssertOnScreen(params string[] names)
    {
        Rect screen = _root.worldBound;
        foreach (string name in names)
        {
            Rect bounds = _root.Q(name).worldBound;
            Assert.That(bounds.width > 0 && bounds.xMin >= -1 && bounds.yMin >= -1 && bounds.xMax <= screen.xMax + 1 && bounds.yMax <= screen.yMax + 1, Is.True, $"{name} at {bounds} leaves {screen}");
        }
    }

    private IEnumerator OpenNew(string way)
    {
        if (!IsVisible("my-bosses-screen"))
            yield return Click(_root.Q<Button>("boss-editor-card"));
        yield return Click("new-boss-button");
        yield return Pick(way);
    }

    private IEnumerator OpenTemplate(string boss)
    {
        yield return OpenNew("Boss als Vorlage");
        yield return Pick(boss);
    }

    private Button FindItem(string title) => _root.Q("editor-list").Query<Button>("editor-item").ToList()
        .First(item => item.Q<Label>(className: "ed-item-title").text == title);

    private IEnumerator Pick(string text)
    {
        List<Button> choices = _root.Query<Button>("editor-pick").ToList();
        Button choice = choices.Find(button => button.Q<Label>(className: "ed-pick-name").text == text);
        Assert.That(choice, Is.Not.Null, $"{text} is not among {string.Join(", ", choices.Select(button => button.Q<Label>(className: "ed-pick-name").text))}");
        return Click(choice);
    }

    private void Commit(string name, string text) => _root.Q(name).Q<TextField>().value = text;

    private static IEnumerator WaitForScene(string scene)
    {
        for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != scene; i++)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(scene));
        yield return null;
    }

    private static IEnumerator Wait(int frames)
    {
        for (int i = 0; i < frames; i++)
            yield return null;
    }

    private static IEnumerator WaitSeconds(float seconds)
    {
        for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            yield return null;
    }

    // Unity itself sometimes stands still for ten seconds when it has no connection to its server.
    private IEnumerator WaitUntilSaved()
    {
        for (float end = Time.realtimeSinceStartup + 30; _root.Q<Label>("editor-saved").text != "Gespeichert" && Time.realtimeSinceStartup < end;)
            yield return null;
    }

    private bool IsVisible(string name) => _root.Q(name).resolvedStyle.display == DisplayStyle.Flex;

    private IEnumerator Click(string name)
    {
        Assert.That(_root.Q<Button>(name), Is.Not.Null, $"There is no {name}.");
        return Click(_root.Q<Button>(name));
    }

    private static IEnumerator Click(Button button)
    {
        Assert.That(button, Is.Not.Null);
        using (var submit = NavigationSubmitEvent.GetPooled())
        {
            submit.target = button;
            button.SendEvent(submit);
        }
        yield return null;
        yield return null;
    }
}
