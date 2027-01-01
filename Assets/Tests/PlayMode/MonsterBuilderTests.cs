using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Monsters from the kit as pictures of bosses.
public partial class BossEditorSceneTests
{
    private MonsterLook SavedMonster(string form = "") => MonsterLook.Read(Saved.FindPicture(form)?.monster);

    private IEnumerator OpenBuilder()
    {
        yield return Click("build-monster-button");
        Assert.That(IsVisible("monster-builder"), Is.True);
    }

    [UnityTest]
    public IEnumerator AMonsterBecomesThePictureOfTheBoss()
    {
        yield return OpenNew("Leer anfangen");
        yield return OpenBuilder();
        yield return Click("monster-cancel-button");
        Assert.That((IsVisible("monster-builder"), Saved.Pictures.Count), Is.EqualTo((false, 0)));

        yield return OpenBuilder();
        yield return Click("monster-roll-button");
        int heads = MonsterParts.Get(MonsterSlot.Head).Count;
        Assert.That(_root.Query<Button>("monster-tile").ToList().Count, Is.EqualTo(heads));
        yield return Click(_root.Query<Button>("monster-tile").ToList()[heads - 1]);
        // Both arms at once.
        yield return Click(_root.Query<Button>("monster-tab").ToList().Single(tab => tab.text == "Arme"));
        yield return Click(_root.Query<Button>("monster-tile").ToList()[1]);
        foreach (Button tab in _root.Query<Button>("monster-tab").ToList())
            yield return Click(tab);
        yield return Click("monster-done-button");
        yield return new WaitForSecondsRealtime(0.8f);

        MonsterLook look = SavedMonster();
        Assert.That(look[MonsterSlot.Head], Is.EqualTo(MonsterParts.Get(MonsterSlot.Head).Last().Number));
        Assert.That(look[MonsterSlot.Arm], Is.EqualTo(MonsterParts.Get(MonsterSlot.Arm)[0].Number));
        Assert.That(look[MonsterSlot.SecondArm], Is.EqualTo(look[MonsterSlot.Arm]));
        yield return Click("editor-undo-button");
        Assert.That(SavedMonster(), Is.Null, "Building a monster is one step.");
    }

    [Test]
    public void MonstersHaveAllPicturesOfABoss()
    {
        var store = new BossStore();
        BossData data = BossGenerator.Create(new SystemRandom(5), 3, out BossIdea idea);
        data.forms.Clear();
        data.forms.Add(new BossFormData { name = "Wütend" });
        CustomBoss boss = store.Add(data, MyBossesScreen.CreatePictures(data, idea));
        using var pictures = new BossPictures(store, name => Resources.Load<BossData>("Bosses/" + name));
        pictures.Apply(boss);

        Assert.That((data.fightPicture.width, data.fightPicture.height), Is.EqualTo((800, 1600)));
        Assert.That((data.banner.width, data.banner.height), Is.EqualTo((1000, 400)));
        Assert.That(data.fightFigure.format, Is.EqualTo(TextureFormat.RGBA32), "The figure falls out of its picture.");
        Assert.That(new Object[] { data.backdrop, data.bannerFigure, data.bannerBackdrop, data.forms[0].fightPicture, data.forms[0].banner }, Has.None.Null);

        Texture2D before = data.fightPicture;
        pictures.Apply(boss);
        Assert.That(data.fightPicture, Is.SameAs(before), "The same monster is not drawn again.");
        pictures.DisposeAll();
        store.Delete(boss);
    }

    [UnityTest]
    public IEnumerator AMonsterNeedsNoUploadedPicture()
    {
        yield return ConnectTo(new FakeCommunity { IsSignedIn = true });
        yield return OpenNew("Leer anfangen");
        yield return OpenBuilder();
        yield return Click("monster-done-button");
        yield return Click("editor-back-button");
        yield return Upload("Anna");
        CommunityUpload upload = _community.Bosses.Values.Single();
        Assert.That((upload.p_template, upload.p_banner, upload.p_pictures.Count), Is.EqualTo((Saved.FindPicture("").monster, "", 0)));

        new BossStore().Delete(Saved);
        yield return ConnectTo(_community);
        yield return Click("community-entry-card");
        Assert.That(_root.Q<Button>("community-card").Query().ToList().Any(element => element.resolvedStyle.backgroundImage.texture != null), Is.True);
        yield return Click("community-copy");
        Assert.That(SavedMonster(), Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator TheBuilderFitsPhones([Values("390x844", "360x640", "844x390")] string size)
    {
        int[] parts = size.Split('x').Select(int.Parse).ToArray();
        Object.FindAnyObjectByType<PanelRenderer>().panelSettings.targetTexture = new RenderTexture(parts[0], parts[1], 24);
        yield return OpenNew("Leer anfangen");
        yield return OpenBuilder();
        yield return Wait(3);
        Rect screen = _root.worldBound;
        foreach (VisualElement element in _root.Query<Button>("monster-tab").ToList().Cast<VisualElement>().Append(_root.Q("monster-done-button")).Append(_root.Q("monster-preview")))
            Assert.That(screen.xMin - 1 <= element.worldBound.xMin && element.worldBound.xMax <= screen.xMax + 1 && element.worldBound.yMax <= screen.yMax + 1, Is.True, element.name);
        Assert.That(_root.Q("monster-preview").worldBound.height, Is.GreaterThan(screen.height * 0.3f));
        Assert.That(_root.Q("monster-choices").worldBound.height, Is.GreaterThan(80));
    }
}
