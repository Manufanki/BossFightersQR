using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Own bosses on the disk of this device.
public class BossStoreTests
{
    private string _folder;

    [SetUp]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"BossStoreTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void RemoveFolder() => Directory.Delete(_folder, true);

    private static BossData Create(string name)
    {
        BossData boss = ScriptableObject.CreateInstance<BossData>();
        boss.bossName = name;
        boss.variables.Add(new BossVariableData { name = "Zorn", start = 2 });
        return boss;
    }

    private BossStore Open() => new BossStore(_folder);

    [Test]
    public void BossesAreStillThereNextTime()
    {
        CustomBoss boss = Open().Add(Create("Kralle"), new[] { new BossPicture { template = "Steinriese" } });
        CustomBoss loaded = Open().Bosses.Single();
        Assert.That((loaded.Id, loaded.Data.bossName, loaded.Data.variables[0].start), Is.EqualTo((boss.Id, "Kralle", 2f)));
        Assert.That(loaded.FindPicture(string.Empty).template, Is.EqualTo("Steinriese"));
        Assert.That(CustomBoss.IsCustom(loaded.Data), Is.True);
        Assert.That(loaded.Data.name, Is.EqualTo(boss.Data.name));
    }

    [Test]
    public void ACopyKeepsItsPictureWhenTheOriginalIsDeleted()
    {
        BossStore store = Open();
        CustomBoss boss = store.Add(Create("Kralle"));
        boss.Pictures.Add(new BossPicture { file = store.AddPicture(boss, new byte[] { 1, 2, 3 }) });
        CustomBoss copy = store.Copy(boss);
        store.Delete(boss);
        Assert.That(Open().Bosses.Single().Data.bossName, Is.EqualTo("Kralle (Kopie)"));
        Assert.That(store.ReadPicture(copy.Pictures[0].file), Is.EqualTo(new byte[] { 1, 2, 3 }));
    }

    [Test]
    public void ReplacedPicturesAreTidiedUp()
    {
        BossStore store = Open();
        CustomBoss boss = store.Add(Create("Kralle"));
        string old = store.AddPicture(boss, new byte[] { 1 });
        string now = store.AddPicture(boss, new byte[] { 2 });
        boss.Pictures.Add(new BossPicture { file = now });
        store.Tidy(boss);
        Assert.That(store.ReadPicture(old), Is.Null);
        Assert.That(store.ReadPicture(now), Is.Not.Null);
    }

    [Test]
    public void ABrokenFileDoesNotHideTheOthers()
    {
        Open().Add(Create("Kralle"));
        File.WriteAllText(Path.Combine(_folder, "broken.json"), "{\"boss\":\"nothing\"}");
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        BossStore store = Open();
        Assert.That((store.Bosses.Count(), store.Unreadable), Is.EqualTo((1, 1)));
    }

    [Test]
    public void AChangeCanBeUndoneAndRedone()
    {
        BossStore store = Open();
        using var draft = new BossDraft(store, new BossPictures(store, _ => null), store.Add(Create("Kralle")));
        Assert.That(draft.CanUndo, Is.False);
        draft.Data.maxHP = 70;
        draft.Touch();
        draft.Settle();
        draft.Data.bossName = "Pranke";
        draft.Touch();
        draft.Undo();
        Assert.That((draft.Data.bossName, draft.Data.maxHP), Is.EqualTo(("Kralle", 70)));
        draft.Undo();
        Assert.That((draft.Data.maxHP, draft.CanUndo, draft.CanRedo), Is.EqualTo((50, false, true)));
        draft.Redo();
        draft.Redo();
        Assert.That((draft.Data.bossName, draft.Data.maxHP), Is.EqualTo(("Pranke", 70)));
        Assert.That(Open().Bosses.Single().Data.bossName, Is.EqualTo("Pranke"));
    }

    [Test]
    public void ThePartOfAPictureKeepsItsShape()
    {
        var picture = new Vector2(1000, 1000);
        Rect upright = BossPictures.GetPart(picture, new PictureCut(), 0.5f);
        Assert.That((upright.x, upright.y, upright.width, upright.height), Is.EqualTo((0.25f, 0f, 0.5f, 1f)));
        Rect topLeft = BossPictures.GetPart(picture, new PictureCut { x = 0, y = 0, zoom = 2 }, 0.5f);
        Assert.That((topLeft.x, topLeft.y, topLeft.width, topLeft.height), Is.EqualTo((0f, 0.5f, 0.25f, 0.5f)));
    }
}
