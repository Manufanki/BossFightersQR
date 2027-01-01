using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// The way of a boss from this device to all players, with a server in memory.
public partial class BossEditorSceneTests
{
    private FakeCommunity _community;

    private IEnumerator ConnectTo(FakeCommunity community)
    {
        _community = community;
        CommunityServer.Service = community;
        yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
        yield return FindRoot();
    }

    [TearDown]
    public void Disconnect()
    {
        CommunityServer.Service = null;
        PlayerPrefs.DeleteKey("AuthorName");
    }

    private IEnumerator Upload(string author)
    {
        yield return Click("my-boss-upload");
        _root.Q("author-input").Q<TextField>().value = author;
        yield return Click("upload-start");
    }

    [UnityTest]
    public IEnumerator AnUploadedBossCanBePlayedByEverybody()
    {
        yield return ConnectTo(new FakeCommunity { IsSignedIn = true });
        yield return OpenTemplate("Der Steinriese");
        yield return Click("editor-back-button");
        yield return Upload("Anna");
        Assert.That(_community.Bosses.Values.Single().p_author, Is.EqualTo("Anna"));
        Assert.That(Saved.Online.changed, Is.EqualTo(Saved.Changed));
        yield return Click("editor-sheet-close");
        Assert.That(_root.Q("my-boss-upload"), Is.Null, "Nothing has changed since.");

        // Somebody without an account and without this boss.
        _community.IsSignedIn = false;
        new BossStore().Delete(Saved);
        yield return ConnectTo(_community);
        yield return Click("community-entry-card");
        yield return Click("community-card");
        Assert.That(IsVisible("boss-info-screen"), Is.True);
        Assert.That(_root.Q<Label>("boss-info-name").text, Is.EqualTo("Der Steinriese (Kopie)"));
        yield return Click("boss-info-back-button");
        Assert.That(IsVisible("community-screen"), Is.True);

        yield return Click("community-copy");
        Assert.That(IsVisible("boss-editor-screen"), Is.True);
        Assert.That(Saved.Id, Is.Not.EqualTo(_community.Bosses.Keys.Single()));
        Assert.That(Saved.Online.changed, Is.Empty);
    }

    [UnityTest]
    public IEnumerator UploadingNeedsAnAccount()
    {
        yield return ConnectTo(new FakeCommunity());
        yield return OpenTemplate("Der Prinz");
        yield return Click("editor-back-button");
        yield return Click("my-boss-upload");
        yield return Click("sign-in-button");
        Assert.That(_community.Note, Is.EqualTo(Saved.Id));

        // The page opens again after Google.
        _community.IsSignedIn = true;
        yield return ConnectTo(_community);
        Assert.That(IsVisible("my-bosses-screen"), Is.True);
        Assert.That(_root.Q("author-input"), Is.Not.Null, "The upload goes on.");
    }

    [UnityTest]
    public IEnumerator PicturesAreMadeSmallEnoughAndOnlySentOnce()
    {
        // Noise is the worst case for JPEG.
        var noise = new Texture2D(1600, 1600, TextureFormat.RGB24, false);
        var random = new System.Random(1);
        var bytes = new byte[1600 * 1600 * 3];
        random.NextBytes(bytes);
        noise.LoadRawTextureData(bytes);
        noise.Apply();
        var store = new BossStore();
        CustomBoss boss = store.Add(MyBossesScreen.CreateEmpty());
        boss.Pictures.Add(new BossPicture { file = store.AddPicture(boss, noise.EncodeToJPG(95)) });
        store.Save(boss);

        yield return ConnectTo(new FakeCommunity { IsSignedIn = true });
        yield return Click("boss-editor-card");
        yield return Upload("Anna");
        CommunityUpload first = _community.Bosses.Values.Single();
        Assert.That(first.p_pictures, Has.Count.EqualTo(1));
        Assert.That(first.p_banner, Is.Not.Empty);
        Assert.That(_community.Files[first.p_banner].Length, Is.LessThan(60 * 1024));
        yield return Click("editor-sheet-close");

        yield return Click("my-boss-card");
        _root.Q("boss-name-input").Q<TextField>().value = "Rausch";
        yield return Click("editor-back-button");
        yield return Upload("Anna");
        CommunityUpload second = _community.Bosses.Values.Single();
        Assert.That(second.p_name, Is.EqualTo("Rausch"));
        Assert.That(second.p_pictures, Is.EqualTo(first.p_pictures));
    }

    [UnityTest]
    public IEnumerator ABossFollowsItsAuthorToAnotherDevice()
    {
        yield return ConnectTo(new FakeCommunity { IsSignedIn = true });
        yield return OpenTemplate("Der Prinz");
        yield return Click("editor-back-button");
        yield return Upload("Anna");
        string id = Saved.Id;
        Directory.Delete(Folder, true);

        yield return ConnectTo(_community);
        yield return Click("boss-editor-card");
        Assert.That(_root.Q("my-boss-card"), Is.Null);
        yield return Click("online-boss-card");
        Assert.That(Saved.Id, Is.EqualTo(id));
        Assert.That(Saved.Online.changed, Is.EqualTo(Saved.Changed));

        yield return Click("my-boss-remove");
        yield return Click("editor-sheet-yes");
        Assert.That(_community.Bosses, Is.Empty);
        Assert.That(Saved.Online.changed, Is.Empty);
        Assert.That(_root.Q("my-boss-upload"), Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator WithoutAConnectionTheListSaysSo()
    {
        yield return ConnectTo(new FakeCommunity { Error = CommunityErrors.NoConnection });
        yield return Click("community-entry-card");
        Assert.That(_root.Q<Label>("community-hint").text, Is.EqualTo(CommunityErrors.Describe(CommunityErrors.NoConnection)));
        _community.Error = string.Empty;
        yield return Click("community-more-button");
        Assert.That(_root.Q<Label>("community-hint").text, Does.StartWith("Hier ist noch niemand"));
    }

    [UnityTest]
    public IEnumerator AFightLeadsBackToTheListOfAllBosses()
    {
        yield return ConnectTo(new FakeCommunity { IsSignedIn = true });
        yield return OpenNew("Leer anfangen");
        yield return Click("editor-back-button");
        var store = new BossStore();
        CustomBoss boss = store.Bosses.Single();
        boss.Pictures.Add(new BossPicture { file = store.AddPicture(boss, new Texture2D(300, 400).EncodeToJPG()) });
        store.Save(boss);
        var groups = new GroupStore();
        groups.Create().members.Add(new PartyMember { hero = HeroType.Elf, heroClass = ClassType.Mage, name = "Lisa" });
        groups.Save();
        yield return ConnectTo(_community);
        yield return Click("boss-editor-card");
        yield return Upload("Anna");

        yield return ConnectTo(_community);
        yield return Click("community-entry-card");
        yield return Click("community-card");
        yield return Click("start-fight-button");
        yield return WaitForScene(GameScenes.Fight);
        BossData fought = FightRequest.Current.Boss;
        Assert.That(fought.fightPicture != null, Is.True, "The picture is gone when the fight starts.");
        GameSession session = Object.FindAnyObjectByType<GameManager>().Session;
        Assert.That(session.Boss.BossName, Is.EqualTo("Neuer Boss"));
        session.Boss.TakeDamage(999, DamageType.True);
        yield return null;
        yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
        yield return FindRoot();
        Assert.That(IsVisible("community-screen"), Is.True);
        Assert.That(new GroupStore().Active.rank, Is.EqualTo(0));
        // Another boss while the last fight is still remembered.
        yield return Click("community-card");
        Assert.That(IsVisible("boss-info-screen"), Is.True);
    }

    [UnityTest]
    public IEnumerator TheListsFitPhones([Values("390x844", "360x640", "844x390")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return ConnectTo(new FakeCommunity { IsSignedIn = true });
        yield return OpenTemplate("Der Prinz");
        yield return Click("editor-back-button");
        yield return Upload("Anna");
        yield return Click("editor-sheet-close");
        yield return Wait(3);
        // The widest row: fighting, taking offline, copying and deleting.
        Rect screen = _root.worldBound;
        foreach (Button button in _root.Q("my-bosses-screen").Query<Button>(className: "ed-button").ToList())
            Assert.That(button.worldBound.xMin >= 0 && button.worldBound.xMax <= screen.xMax, Is.True, $"{button.text} at {button.worldBound} leaves {screen}");
        AssertOnScreen("account-button");
        yield return Click("my-bosses-back-button");
        yield return Click("community-entry-card");
        yield return Wait(3);
        AssertOnScreen("community-back-button", "community-search");
        Assert.That(_root.Q("community-card").worldBound.xMax, Is.LessThanOrEqualTo(screen.xMax));
    }
}
