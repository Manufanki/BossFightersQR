using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Builds campaigns in the real menu scene, plays them and shares them.
public partial class BossEditorSceneTests
{
    private static CustomCampaign SavedCampaign => new CampaignStore().Campaigns.First();
    private static CampaignProgress Progress => new CampaignProgressStore().GetAll(new GroupStore().Active.id).Single();

    private IEnumerator OpenNewCampaign(string way)
    {
        if (!IsVisible("my-campaigns-screen"))
            yield return Click("campaign-editor-card");
        yield return Click("new-campaign-button");
        yield return Pick(way);
    }

    private IEnumerator WaitUntilCampaignSaved()
    {
        for (float end = Time.realtimeSinceStartup + 30; !_root.Q<Label>("campaign-editor-saved").text.EndsWith("Gespeichert") && Time.realtimeSinceStartup < end;)
            yield return null;
    }

    private void AssertVisible(string screen) => Assert.That(IsVisible(screen), Is.True, $"{screen} is hidden.");

    // Two stages with a story everywhere, and an own card in the first chest.
    private static CustomCampaign CreateCampaign()
    {
        var cards = new CardStore();
        CardData card = MyCardsScreen.CreateEmpty();
        card.cardName = "Pfanne des Grauens";
        CampaignPlan plan = MyCampaignsScreen.CreateEmpty();
        plan.title = "Der gestohlene Mond";
        plan.description = "Jemand hat den Mond gestohlen.";
        plan.intro.Add(CreatePage("Der Mond ist weg."));
        plan.intro.Add(CreatePage("Die Spur führt in den Keller."));
        plan.stages.Add(CampaignStage.Create());
        for (int i = 0; i < 2; i++)
        {
            CampaignStage stage = plan.stages[i];
            BossData boss = Resources.LoadAll<BossData>("Bosses").OrderBy(other => other.rank).First(other => other.rank > i && other.attacks.Count > 0 && other.modularTriggers.All(trigger => trigger.triggerName != "Auferstehung"));
            stage.title = $"Kapitel {i + 1}";
            stage.boss = boss.name;
            stage.before.Add(CreatePage($"Vor Kampf {i + 1}"));
            stage.after.Add(CreatePage($"Nach Kampf {i + 1}"));
        }
        plan.stages[0].loot.Add(cards.Add(card, new BossPicture { template = HeroDeck.GetLoot(Resources.LoadAll<CardData>("Cards"), 2)[0].name }).Data.name);
        plan.stages[0].loot.AddRange(HeroDeck.GetLoot(Resources.LoadAll<CardData>("Cards"), 1).Take(3).Select(other => other.name));
        return new CampaignStore().Add(plan);
    }

    private static StoryPage CreatePage(string text) => new StoryPage { text = text, picture = new StoryPicture { figure = StoryPicture.StageBoss } };

    private static void CreateHeroes(bool hasPrintedCards = false)
    {
        var groups = new GroupStore();
        HeroGroup group = groups.Create();
        group.members.Add(new PartyMember { hero = HeroType.Elf, heroClass = ClassType.Mage, seat = 0, name = "Lia", usesPrintedCards = hasPrintedCards });
        group.members.Add(new PartyMember { hero = HeroType.Dwarf, heroClass = ClassType.Warrior, seat = 3, name = "Borin", usesPrintedCards = hasPrintedCards });
        groups.Save();
        new GameSettings().VirtualCards = !hasPrintedCards;
    }

    private IEnumerator Reload()
    {
        yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
        yield return FindRoot();
    }

    private IEnumerator ReadStory(string expected)
    {
        AssertVisible("story-screen");
        Assert.That(_root.Q<Label>("story-text").text, Is.EqualTo(expected));
        yield return Click("story-next-button");
    }

    [UnityTest]
    public IEnumerator AnEmptyCampaignGetsStoryMonsterAndLoot()
    {
        yield return OpenNewCampaign("Leer anfangen");
        AssertVisible("campaign-editor-screen");
        yield return Click("campaign-stage-item");
        Assert.That(_root.Q("campaign-stage-tabs").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
        yield return Click("new-page-button");
        _root.Q("page-text-input").Q<TextField>().value = "Die Spur aus Mondstaub endet an einer Küchentür.";
        yield return Click("pick-scene-button");
        yield return Pick("Keller");
        yield return Click("pick-figure-button");
        yield return Pick("Niemand");

        yield return Click("stage-tab-boss");
        yield return Click("stage-any-boss");
        yield return Pick("Der Steinriese");
        yield return WaitSeconds(1);
        Assert.That(_root.Q<Label>(className: "ce-chance").text, Does.StartWith("Duo gewinnt"));

        yield return Click("stage-tab-loot");
        yield return Click("chest-fill");
        yield return Click("chest-random-card");
        yield return WaitUntilCampaignSaved();
        int cards = _root.Query<Button>("chest-card").ToList().Count;
        Assert.That(_root.Query<Label>(className: "ce-own").ToList(), Has.Count.EqualTo(1));
        yield return Click(_root.Query<Button>("chest-remove").First());
        yield return WaitUntilCampaignSaved();

        CampaignStage stage = SavedCampaign.Plan.stages.Single();
        Assert.That(stage.before.Single().text, Does.StartWith("Die Spur"));
        Assert.That(MonsterLook.GetSceneName(stage.before.Single().picture.scene), Is.EqualTo("Keller"));
        Assert.That(stage.title, Is.EqualTo("Der Steinriese"));
        Assert.That(stage.loot, Has.Count.EqualTo(cards - 1));
        yield return Click("campaign-editor-undo-button");
        Assert.That(SavedCampaign.Plan.stages.Single().loot, Has.Count.EqualTo(cards));

        yield return Click("campaign-tab-check");
        Assert.That(_root.Q("campaign-problem"), Is.Null);
        yield return Click("campaign-tab-general");
        _root.Q("campaign-name-input").Q<TextField>().value = "Der gestohlene Mond";
        yield return Click("campaign-editor-back-button");
        AssertVisible("my-campaigns-screen");
        Assert.That(SavedCampaign.Plan.title, Is.EqualTo("Der gestohlene Mond"));
    }

    [UnityTest]
    public IEnumerator AProblemLeadsToItsPlace()
    {
        yield return OpenNewCampaign("Leer anfangen");
        yield return Click("campaign-tab-check");
        yield return Click("campaign-problem");
        Assert.That(_root.Q("stage-random-boss"), Is.Not.Null);
        yield return Click("campaign-editor-play-button");
        Assert.That(_root.Q<Label>("editor-sheet-title").text, Is.EqualTo("Noch nicht bereit"));
    }

    [UnityTest]
    public IEnumerator TheOtherEditorsLeadBackToTheStage()
    {
        CreateCampaign();
        yield return Reload();
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-edit");
        yield return Click("campaign-stage-item");
        yield return Click("stage-tab-boss");
        yield return Click("stage-new-boss");
        AssertVisible("boss-editor-screen");
        _root.Q("boss-name-input").Q<TextField>().value = "Der Küchenschreck";
        yield return WaitUntilSaved();
        // Even a trial of the boss does not lose the way.
        yield return Click("editor-trial-button");
        yield return Pick("Fortgeschrittene");
        yield return WaitForScene(GameScenes.Fight);
        yield return Reload();
        AssertVisible("boss-editor-screen");
        yield return Click("editor-back-button");
        AssertVisible("campaign-editor-screen");
        Assert.That(_root.Q("stage-edit-boss"), Is.Not.Null);
        Assert.That(SavedCampaign.Plan.stages[0].boss, Is.EqualTo(Saved.Data.name));

        yield return Click("stage-tab-loot");
        yield return Click("chest-new-card");
        AssertVisible("card-editor-screen");
        yield return Click("card-editor-back-button");
        AssertVisible("campaign-editor-screen");
        Assert.That(_root.Query<Label>(className: "ce-own").ToList(), Has.Count.EqualTo(2));
        Assert.That(SavedCampaign.Plan.stages[0].loot, Has.Count.EqualTo(5));
    }

    [UnityTest]
    public IEnumerator ADeletedCardNamesItsCampaign()
    {
        CreateCampaign();
        yield return Reload();
        yield return Click("card-editor-card");
        yield return Click("my-card-delete");
        Assert.That(_root.Q("editor-sheet-content").Q<Label>(className: "ed-sheet-text").text, Does.Contain("Der gestohlene Mond"));
    }

    [UnityTest]
    public IEnumerator AGroupPlaysACampaignWithItsOwnRankAndLoot()
    {
        CreateCampaign();
        CreateHeroes();
        yield return Reload();
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-play");
        yield return ReadStory("Der Mond ist weg.");
        yield return ReadStory("Die Spur führt in den Keller.");
        AssertVisible("campaign-map-screen");
        Assert.That(_root.Query<Button>("map-stage").ToList().Select(button => button.enabledSelf), Is.EqualTo(new[] { true, false }));
        yield return Click("map-next-button");
        yield return ReadStory("Vor Kampf 1");
        AssertVisible("boss-info-screen");
        yield return Click("start-fight-button");
        AssertVisible("deck-screen");
        yield return Click("deck-start-button");
        yield return WaitForScene(GameScenes.Fight);

        var manager = Object.FindAnyObjectByType<GameManager>();
        manager.Session.Boss.TakeDamage(9999, DamageType.True);
        yield return null;
        Assert.That(manager.Loot.Cards, Has.Count.EqualTo(4));
        CardData own = manager.Loot.Cards.Single(card => card.IsMadeByPlayers);
        Assert.That(own.picture != null, Is.True);
        Assert.That(manager.Loot.Choose(manager.Loot.Members[0], own), Is.True);
        yield return Reload();

        yield return ReadStory("Nach Kampf 1");
        AssertVisible("campaign-map-screen");
        Assert.That((Progress.rank, Progress.stage, new GroupStore().Active.rank), Is.EqualTo((1, 1, 0)));
        Assert.That(new GroupStore().Active.members.SelectMany(member => member.loot), Is.Empty);
        Assert.That(_root.Q<Label>("map-star").text, Is.EqualTo("1"));

        // The card is in the next fight.
        yield return Click("menu-popup-close");
        yield return Click("map-next-button");
        yield return ReadStory("Vor Kampf 2");
        yield return Click("start-fight-button");
        yield return Click("deck-start-button");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        CardPiles piles = session.Table.Seats[0];
        Assert.That(piles.Hand.Concat(piles.DrawPile).Count(card => card.cardName == "Pfanne des Grauens"), Is.EqualTo(1));
        // A defeat changes nothing.
        yield return Reload();
        AssertVisible("campaign-map-screen");
        Assert.That(Progress.stage, Is.EqualTo(1));

        yield return Click("map-back-button");
        AssertVisible("overview-screen");
        Assert.That(_root.Q("begun-campaign-card").Q<Label>(className: "banner-note").text, Is.EqualTo("Etappe 2 von 2"));
        yield return Click("begun-campaign-card");
        AssertVisible("campaign-map-screen");
    }

    [UnityTest]
    public IEnumerator APrintedOwnCardIsReadInTheFight()
    {
        CustomCampaign campaign = CreateCampaign();
        CreateHeroes(true);
        string group = new GroupStore().Active.id;
        new CampaignProgressStore().Save(new CampaignProgress { campaign = campaign.Id, group = group, sawIntro = true, rank = 1, victories = { new BossVictory { boss = campaign.Plan.stages[0].id } } });
        yield return Reload();
        yield return Click("begun-campaign-card");
        yield return Click("map-next-button");
        yield return ReadStory("Vor Kampf 2");
        yield return Click("start-fight-button");
        yield return WaitForScene(GameScenes.Fight);
        Assert.That(FightRequest.Current.Decks, Is.Null);
        string code = new CardStore().Cards.Single().Code;
        Assert.That(new CardRegistry(FightRequest.Current.Run.AllCards).TryGetCard(code, out CardData card), Is.True);
        Assert.That(card.cardName, Is.EqualTo("Pfanne des Grauens"));
    }

    [UnityTest]
    public IEnumerator PlayingFromTheEditorChangesNoProgress()
    {
        CreateCampaign();
        yield return Reload();
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-edit");
        yield return Click(_root.Query<Button>("campaign-stage-item").AtIndex(1));
        yield return Click("show-story-button");
        yield return ReadStory("Vor Kampf 2");
        AssertVisible("campaign-editor-screen");

        yield return Click("campaign-editor-play-button");
        yield return ReadStory("Vor Kampf 2");
        yield return Click("start-fight-button");
        yield return Click("deck-start-button");
        yield return WaitForScene(GameScenes.Fight);
        Object.FindAnyObjectByType<GameManager>().Session.Boss.TakeDamage(9999, DamageType.True);
        yield return null;
        yield return Reload();
        yield return ReadStory("Nach Kampf 2");
        AssertVisible("campaign-map-screen");
        Assert.That(new GroupStore().Groups, Is.Empty);
        if (_root.Q("menu-popup").resolvedStyle.display == DisplayStyle.Flex)
            yield return Click("menu-popup-close");
        yield return Click("map-back-button");
        AssertVisible("campaign-editor-screen");

        yield return Click("stage-tab-boss");
        yield return Click("stage-trial-button");
        yield return WaitForScene(GameScenes.Fight);
        yield return Reload();
        AssertVisible("campaign-editor-screen");
        Assert.That(_root.Q("stage-trial-button"), Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator ARandomCampaignCanBePlayedAtOnce()
    {
        yield return OpenNewCampaign("Zufällige Kampagne");
        // Two stages are enough here.
        foreach (Button fewer in _root.Q("editor-sheet-content").Query<Button>(className: "ed-step").ToList().Take(1))
        {
            yield return Click(fewer);
            yield return Click(fewer);
        }
        yield return Click("invent-campaign-button");
        for (float end = Time.realtimeSinceStartup + 90; !IsVisible("campaign-editor-screen") && Time.realtimeSinceStartup < end;)
            yield return null;
        AssertVisible("campaign-editor-screen");
        Assert.That(SavedCampaign.Plan.stages.Count, Is.EqualTo(2));
        Assert.That(SavedCampaign.Plan.stages[0].loot, Has.Count.EqualTo(4));
        yield return Click("campaign-tab-check");
        Assert.That(_root.Query<Button>("campaign-problem").ToList().Where(button => button.ClassListContains("ed-problem-button")).Select(button => button.text), Is.Empty);
    }

    [UnityTest]
    public IEnumerator TheCardsOfACampaignBecomeOnePdf()
    {
        string path = Path.Combine(FileSaver.Folder, "Der-gestohlene-Mond.pdf");
        File.Delete(path);
        CreateCampaign();
        yield return Reload();
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-edit");
        yield return Click("campaign-tab-general");
        yield return Click("print-campaign-button");
        for (float end = Time.realtimeSinceStartup + 30; !File.Exists(path) && Time.realtimeSinceStartup < end;)
            yield return null;
        Assert.That(new FileInfo(path).Length, Is.GreaterThan(100000), "The front is empty.");
        Assert.That(_root.Q<Button>("print-campaign-button").enabledSelf, Is.True);
        File.Copy(path, Path.Combine(FileSaver.Folder, "test-sheet.pdf"), true);
        File.Delete(path);
    }

    [UnityTest]
    public IEnumerator AnUploadedCampaignCanBePlayedByEverybody()
    {
        CreateCampaign();
        yield return ConnectTo(new FakeCommunity { IsSignedIn = true });
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-upload");
        _root.Q("author-input").Q<TextField>().value = "Anna";
        yield return Click("upload-start");
        CampaignUpload upload = _community.Campaigns.Values.Single();
        Assert.That((upload.p_author, upload.p_stages), Is.EqualTo(("Anna", 2)));
        Assert.That(SavedCampaign.Online.changed, Is.EqualTo(SavedCampaign.Changed));

        // Somebody else without an account.
        foreach (string folder in Folders)
            Directory.Delete(folder, true);
        _community.IsSignedIn = false;
        CreateHeroes();
        yield return ConnectTo(_community);
        yield return Click("community-campaigns-card");
        yield return Click("community-campaign-card");
        yield return ReadStory("Der Mond ist weg.");
        yield return Click("story-next-button");
        yield return Click("map-next-button");
        yield return Click("story-next-button");
        yield return Click("start-fight-button");
        yield return Click("deck-start-button");
        yield return WaitForScene(GameScenes.Fight);
        var manager = Object.FindAnyObjectByType<GameManager>();
        manager.Session.Boss.TakeDamage(9999, DamageType.True);
        yield return null;
        Assert.That(manager.Loot.Cards.Count(card => card.cardName == "Pfanne des Grauens" && card.picture != null), Is.EqualTo(1));
        yield return Reload();
        yield return ReadStory("Nach Kampf 1");
        yield return Click("menu-popup-close");
        yield return Click("map-back-button");
        Assert.That(new CampaignStore().Campaigns, Is.Empty);

        // The group finds it again although it is not on this device.
        FightRequest.Current = null;
        yield return ConnectTo(_community);
        yield return Click("begun-campaign-card");
        AssertVisible("campaign-map-screen");
        Assert.That(_root.Q<Label>("map-star").text, Is.EqualTo("1"));
        yield return Click("map-back-button");

        yield return Click("community-campaigns-card");
        yield return Click("community-campaign-copy");
        AssertVisible("campaign-editor-screen");
        Assert.That(SavedCampaign.Plan.title, Is.EqualTo("Der gestohlene Mond (Kopie)"));
        Assert.That(SavedCampaign.Plan.stages[0].loot, Does.Contain(SavedCard.Data.name));
    }

    [UnityTest]
    public IEnumerator UploadingACampaignNeedsAnAccount()
    {
        CreateCampaign();
        yield return ConnectTo(new FakeCommunity());
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-upload");
        yield return Click("sign-in-button");
        _community.IsSignedIn = true;
        yield return ConnectTo(_community);
        AssertVisible("my-campaigns-screen");
        Assert.That(_root.Q("author-input"), Is.Not.Null, "The upload goes on.");
    }

    [UnityTest]
    public IEnumerator TheCampaignScreensFitPhonesAndTablets([Values("390x844", "360x640", "844x390", "768x1024", "1280x720")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        CreateCampaign();
        CreateHeroes();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return Reload();
        yield return Wait(4);
        Rect screen = _root.worldBound;
        foreach (BannerCard card in _root.Q("overview-list").Query<BannerCard>().ToList())
            Assert.That(card.worldBound.xMin >= 0 && card.worldBound.xMax <= screen.xMax, Is.True, $"{card.name} leaves the screen.");
        VisualElement[] tiles = { _root.Q("boss-editor-card"), _root.Q("card-editor-card"), _root.Q("campaign-editor-card") };
        Assert.That(tiles.Select(tile => tile.worldBound.y).Distinct().Count(), Is.EqualTo(1), "The workshop needs more than one row.");

        yield return Click("campaign-editor-card");
        yield return Wait(3);
        foreach (Button button in _root.Q("my-campaigns-screen").Query<Button>(className: "ed-button").ToList())
            Assert.That(button.worldBound.xMin >= 0 && button.worldBound.xMax <= screen.xMax, Is.True, $"{button.text} leaves the screen.");
        yield return Click("my-campaign-edit");
        string[] header = { "campaign-editor-back-button", "campaign-editor-name", "campaign-editor-undo-button", "campaign-editor-redo-button", "campaign-editor-play-button" };
        foreach (string tab in new[] { "general", "check", "stages" })
        {
            yield return Click($"campaign-tab-{tab}");
            yield return Wait(3);
            AssertOnScreen(header);
            AssertOnScreen("campaign-tab-stages", "campaign-tab-general", "campaign-tab-check");
            AssertRowsFit(tab == "stages" ? "campaign-editor-list" : "campaign-editor-form");
        }
        yield return Click("campaign-stage-item");
        foreach (string tab in new[] { "story", "boss", "loot" })
        {
            yield return Click($"stage-tab-{tab}");
            yield return Wait(3);
            AssertOnScreen(header);
            AssertOnScreen("stage-tab-story", "stage-tab-boss", "stage-tab-loot");
            AssertRowsFit("campaign-editor-form");
        }
        yield return Click("stage-tab-story");
        yield return Click("show-story-button");
        yield return Wait(3);
        AssertOnScreen("story-text", "story-next-button");
        yield return Click("story-next-button");
        yield return Click("campaign-editor-play-button");
        yield return Click("story-next-button");
        if (IsVisible("story-screen"))
            yield return Click("story-next-button");
        yield return Wait(4);
        AssertOnScreen("map-back-button", "map-settings-button", "map-next-button", "map-title");
        Rect map = _root.Q("map-scroll").worldBound;
        foreach (Button node in _root.Query<Button>("map-stage").ToList())
            Assert.That(node.worldBound.xMin >= 0 && node.worldBound.xMax <= screen.xMax && node.worldBound.width > 60, Is.True, $"{node.worldBound} leaves {map}");
    }

    private void AssertRowsFit(string name)
    {
        Rect form = _root.Q(name).worldBound;
        Assert.That(form.width, Is.GreaterThan(200), $"{name} has no room.");
        foreach (string row in new[] { "ed-row", "ed-buttons", "ed-pick", "ed-item", "ce-facts", "card-grid" })
            foreach (VisualElement child in _root.Q(name).Query(className: row).ToList().SelectMany(box => box.Children()))
                Assert.That(child.worldBound.xMax, Is.LessThanOrEqualTo(form.xMax + 1), $"{child.name} {(child as TextElement)?.text} in {row} is cut off.");
    }

    private Button FindPlace(string item) => _root.Query<Button>("campaign-item").ToList().Cast<CardView>().Single(tile => tile.Card.cardName == item).parent.Q<Button>("item-place");

    [UnityTest]
    public IEnumerator ItemsAreUnlockedWhereTheCampaignSaysSo([Values("390x844", "844x390", "1280x720")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        CreateCampaign();
        CreateHeroes();
        yield return Reload();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return Wait(4);
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-edit");
        yield return Click("campaign-tab-items");
        Assert.That(_root.Query<Button>("item-place").ToList(), Is.Empty, "At first they follow the rank.");
        yield return Click(_root.Query<Button>(className: "ed-option").ToList().Find(button => button.text == "Selbst festlegen"));
        Assert.That((FindPlace("Rucksack").text, FindPlace("Glücksbringer").text, FindPlace("Trinkschlauch").text), Is.EqualTo(("Von Anfang an", "Nach Etappe 1", "Nicht dabei")));
        yield return Click(FindPlace("Rucksack"));
        yield return Pick("Nach Etappe 1");
        yield return Click(FindPlace("Glücksbringer"));
        yield return Pick("Nicht dabei");
        yield return Wait(4);
        AssertRowsFit("campaign-editor-form");

        yield return Click("item-new");
        AssertVisible("card-editor-screen");
        _root.Q("card-name-input").Q<TextField>().value = "Kompass";
        yield return WaitUntilCardSaved();
        yield return Click("card-editor-back-button");
        AssertVisible("campaign-editor-screen");
        Assert.That(FindPlace("Kompass").text, Is.EqualTo("Von Anfang an"));
        yield return WaitUntilCampaignSaved();
        CampaignPlan plan = SavedCampaign.Plan;
        Assert.That(plan.startItems, Has.Count.EqualTo(2).And.Contain("Heiltrank"));
        Assert.That(plan.stages[0].loot, Does.Contain("Rucksack").And.Not.Contain("Glücksbringer"));
    }
}
