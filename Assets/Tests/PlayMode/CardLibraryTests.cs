using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The library of all cards: switching cards on, uploading own ones and making PDFs.
public partial class BossEditorSceneTests
{
    private IEnumerator UploadNewCard(string name, FakeCommunity community, bool withPicture = false)
    {
        var store = new CardStore();
        CardData data = MyCardsScreen.CreateEmpty();
        data.cardName = name;
        CustomCard card = store.Add(data, new BossPicture { template = "Hypernova" });
        if (withPicture)
            card.Picture = new BossPicture { file = store.AddPicture(card, new Texture2D(300, 400).EncodeToJPG()) };
        store.Save(card);
        yield return ConnectTo(community);
        yield return Click("card-editor-card");
        yield return Click("my-card-upload");
        _root.Q("author-input").Q<TextField>().value = "Anna";
        yield return Click("upload-start");
    }

    private IEnumerator OpenLibrary(bool players)
    {
        yield return Click("card-library-card");
        yield return Click(players ? "library-players-tab" : "library-game-tab");
        yield return Wait(5);
    }

    private Button FindCard(string name) => _root.Q("library-list").Query<Button>("library-card").ToList().Cast<CardView>().First(card => card.Card.cardName == name);

    private static IEnumerator WaitForFile(string path)
    {
        for (float end = Time.realtimeSinceStartup + 60; !File.Exists(path) && Time.realtimeSinceStartup < end;)
            yield return null;
        Assert.That(File.Exists(path), Is.True, path);
    }

    private static int CountInPdf(string path, string what)
    {
        string text = System.Text.Encoding.GetEncoding("ISO-8859-1").GetString(File.ReadAllBytes(path));
        return (text.Length - text.Replace(what, string.Empty).Length) / what.Length;
    }

    [UnityTest]
    public IEnumerator AnUploadedCardCanBeActivatedAndScannedByEverybody()
    {
        yield return UploadNewCard("Glutklinge", new FakeCommunity { IsSignedIn = true }, true);
        Assert.That(_root.Q<Label>("editor-sheet-title").text, Is.EqualTo("Hochgeladen"));
        Assert.That(SavedCard.Online.changed, Is.EqualTo(SavedCard.Changed));
        string code = SavedCard.Code;

        // Somebody without an account and without this card.
        _community.IsSignedIn = false;
        new CardStore().Delete(SavedCard);
        var groups = new GroupStore();
        groups.Create().members.Add(new PartyMember { hero = HeroType.Elf, heroClass = ClassType.Mage });
        groups.Save();
        yield return ConnectTo(_community);
        yield return OpenLibrary(true);
        Assert.That(((CardView)FindCard("Glutklinge")).IsSelected, Is.False);
        yield return Click(FindCard("Glutklinge"));
        Assert.That(((CardView)FindCard("Glutklinge")).IsSelected, Is.True);
        Assert.That(new CardCollection().Taken.Single().Code, Is.EqualTo(code));

        yield return Click("library-back-button");
        yield return Click(_root.Query<Button>("campaign-card").First());
        yield return Click(_root.Q("boss-list-screen").Query<Button>(className: "banner-card").First());
        yield return Click("start-fight-button");
        yield return WaitForScene(GameScenes.Fight);
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        for (int i = 0; i < 600 && !session.CanScanCard; i++)
        {
            if (session.Dialogs.HasActiveMessagePopup)
                session.DismissMessagePopup();
            else if (session.Dialogs.HasActivePhasePopup)
                session.DismissPhasePopup();
            else if (session.Dialogs.IsStartPlayerSelectionActive)
                session.HandlePlayerPanelClicked(session.Players[0]);
            yield return null;
        }
        Assert.That(session.UseCardByQrId(code), Is.True);

        // Without a connection it is still there and can be switched off.
        FightRequest.Current = null;
        yield return ConnectTo(new FakeCommunity { Error = CommunityErrors.NoConnection });
        yield return OpenLibrary(true);
        Assert.That(_root.Q<Label>("library-hint").text, Is.EqualTo(CardErrors.Describe(CommunityErrors.NoConnection)));
        yield return Click(_root.Q("library-filter").Query<Button>().ToList().Find(button => button.text == "Aktivierte"));
        yield return Wait(5);
        yield return Click(FindCard("Glutklinge"));
        Assert.That(new CardCollection().Taken, Is.Empty);
        // And on again, although its file is gone.
        yield return Click(FindCard("Glutklinge"));
        Assert.That(new CardCollection().ReadPicture(new CardCollection().Taken.Single().Picture.file), Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator ACodeThatIsTakenIsReplacedWhileUploading()
    {
        var community = new FakeCommunity { IsSignedIn = true };
        // No code is free at first.
        var store = new CardStore();
        CustomCard card = store.Add(MyCardsScreen.CreateEmpty());
        string code = card.Code;
        community.Codes[code] = "somebody else";
        yield return ConnectTo(community);
        yield return Click("card-editor-card");
        yield return Click("my-card-upload");
        _root.Q("author-input").Q<TextField>().value = "Anna";
        yield return Click("upload-start");
        Assert.That(_root.Q("editor-sheet-content").Q<Label>().text, Does.Contain("Ein QR-Code war schon vergeben"));
        Assert.That(SavedCard.Code, Is.Not.EqualTo(code));
        Assert.That(community.Codes[SavedCard.Code], Is.EqualTo(SavedCard.Id));
        Assert.That(CardUploader.Read(new CardEntry { id = SavedCard.Id, data = community.Cards.Values.Single().p_data }).Code, Is.EqualTo(SavedCard.Code));
    }

    [UnityTest]
    public IEnumerator CardsOfTheGameCanBeSwitchedOffOneByOneAndTogether()
    {
        yield return OpenLibrary(false);
        yield return Click("library-group");
        yield return Wait(5);
        CardView first = _root.Q("library-list").Query<Button>("library-card").ToList().Cast<CardView>().First();
        Assert.That(first.IsSelected, Is.True);
        yield return Click(first);
        Assert.That(first.IsSelected, Is.False);
        Assert.That(new CardCollection().Owns(first.Card), Is.False);
        yield return Click("library-group-all");
        Assert.That(new CardCollection().Owns(first.Card), Is.True);
        yield return Click("library-group-all");
        Assert.That(_root.Q<Label>(className: "library-group-count").text, Does.StartWith("0 von"));

        _root.Q<TextField>("library-search").value = "Hypernova";
        yield return WaitSeconds(0.8f);
        yield return Click(FindCard("Hypernova"));
        Assert.That(new CardCollection().Owns(((CardView)FindCard("Hypernova")).Card), Is.False);
    }

    [UnityTest]
    public IEnumerator ChosenCardsOfBothKindsBecomeOnePdf()
    {
        string path = Path.Combine(FileSaver.Folder, "Kartenbibliothek.pdf");
        File.Delete(path);
        yield return UploadNewCard("Glutklinge", new FakeCommunity { IsSignedIn = true }, true);
        yield return Click("editor-sheet-close");
        yield return Click("my-cards-back-button");
        yield return OpenLibrary(false);
        yield return Click("library-choose");
        Assert.That(_root.Q<Button>("library-print").enabledSelf, Is.False);
        yield return Click("library-group-all");
        int chosen = int.Parse(_root.Q<Label>("library-count").text.Split(' ')[0]);
        yield return Click("library-players-tab");
        yield return Wait(5);
        yield return Click(FindCard("Glutklinge"));
        Assert.That(_root.Q<Label>("library-count").text, Is.EqualTo($"{chosen + 1} Karten ausgewählt"));
        yield return Click("library-print");
        yield return WaitForFile(path);
        yield return Wait(2);
        // And the back.
        Assert.That(CountInPdf(path, "/Subtype /Image"), Is.EqualTo(chosen + 2));
        Assert.That(CountInPdf(path, "/Type /Page "), Is.EqualTo((chosen + 1 + CardPdf.CardsPerSheet - 1) / CardPdf.CardsPerSheet));
        Assert.That(_root.Q("library-choose"), Is.Not.Null);
        // Choosing for the PDF switches nothing on.
        Assert.That(new CardCollection().Taken, Is.Empty);
        File.Copy(path, Path.Combine(FileSaver.Folder, "test-library.pdf"), true);
        File.Delete(path);
    }

    [UnityTest]
    public IEnumerator AListOfCampaignsOffersTheirCardsAsPdf()
    {
        string path = Path.Combine(FileSaver.Folder, "Mondreise.pdf");
        File.Delete(path);
        CustomCard card = new CardStore().Add(MyCardsScreen.CreateEmpty());
        var plan = new CampaignPlan { title = "Mondreise" };
        plan.stages.Add(CampaignStage.Create());
        plan.stages[0].boss = Resources.LoadAll<BossData>("Bosses").First(boss => boss.attacks.Count > 0).name;
        plan.stages[0].loot.Add(card.Data.name);
        new CampaignStore().Add(plan);
        // The card's code belongs to somebody else, which the campaign finds out as well.
        var community = new FakeCommunity { IsSignedIn = true };
        community.Codes[card.Code] = "somebody else";
        yield return ConnectTo(community);
        yield return Click("campaign-editor-card");
        yield return Click("my-campaign-print");
        yield return WaitForFile(path);
        File.Delete(path);

        yield return Click("my-campaign-upload");
        _root.Q("author-input").Q<TextField>().value = "Anna";
        yield return Click("upload-start");
        Assert.That(community.Campaigns, Has.Count.EqualTo(1));
        Assert.That(community.Codes[SavedCard.Code], Is.EqualTo(card.Id));
        yield return Click("editor-sheet-close");
        yield return Click("my-campaigns-back-button");
        yield return Click("community-campaigns-card");
        yield return Click("community-campaign-print");
        yield return WaitForFile(path);
        File.Delete(path);
    }

    [UnityTest]
    public IEnumerator TheLibraryFitsPhonesAndTablets([Values("390x844", "360x640", "844x390", "768x1024", "1280x720")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return UploadNewCard("Glutklinge", new FakeCommunity { IsSignedIn = true });
        yield return Click("editor-sheet-close");
        yield return Wait(3);
        AssertOnScreen("cards-account-button", "new-card-button", "my-card-remove");
        yield return Click("my-cards-back-button");
        foreach (bool players in new[] { false, true })
        {
            yield return OpenLibrary(players);
            if (!players)
                yield return Click("library-group");
            yield return Wait(5);
            yield return Click("library-choose");
            yield return Wait(3);
            AssertOnScreen("library-back-button", "library-game-tab", "library-players-tab", "library-search", "library-count", "library-cancel", "library-choose-owned", "library-print");
            Assert.That(_root.Q("library-scroll").worldBound.height, Is.GreaterThan(_root.worldBound.height * 0.3f));
            Assert.That(_root.Q("library-game-tab").worldBound.yMax, Is.LessThanOrEqualTo(_root.Q("library-search").worldBound.yMin), "The tabs stand above the list, not below the footer.");
            yield return Click("library-cancel");
            yield return Click("library-back-button");
        }
    }
}
