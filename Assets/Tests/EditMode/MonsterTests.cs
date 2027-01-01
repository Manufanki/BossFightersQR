using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// The kit for monsters: the collection of parts, the short text of a monster and the dice.
public class MonsterTests
{
    private static readonly MonsterSlot[] Slots = Enum.GetValues(typeof(MonsterSlot)).Cast<MonsterSlot>().ToArray();

    [Test]
    public void EveryPartCanBeDrawn()
    {
        var look = MonsterMaker.Create(new SystemRandom(1));
        foreach (MonsterSlot slot in Slots)
        {
            Assert.That(MonsterParts.Get(slot).Count, Is.GreaterThanOrEqualTo(10), slot.ToString());
            Assert.That(MonsterParts.Get(slot).Select(part => part.Number), Is.Unique, slot.ToString());
            foreach (MonsterPart part in MonsterParts.Get(slot))
            {
                Rect bounds = MonsterShape.CreatePart(look, slot, part).Bounds;
                Assert.That((bounds.width > 20, bounds.height > 20, bounds.width < 900, bounds.height < 700), Is.EqualTo((true, true, true, true)), $"{slot} {part.Name}: {bounds}");
            }
        }
    }

    [Test]
    public void AMonsterSurvivesSaving()
    {
        var random = new SystemRandom(2);
        for (int i = 0; i < 200; i++)
        {
            MonsterLook look = MonsterMaker.Create(random);
            string text = look.Write();
            MonsterLook read = MonsterLook.Read(text);
            Assert.That(read.Write(), Is.EqualTo(text));
            Assert.That(Slots.All(slot => read[slot] == look[slot]), Is.True);
            // The server takes no more for the picture of a boss without a file.
            Assert.That(text.Length, Is.LessThanOrEqualTo(60));
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("04 Der Steinriese")]
    [TestCase("M1")]
    [TestCase("M1--------------------------------")]
    public void OtherTextsAreNoMonsters(string text) => Assert.That(MonsterLook.Read(text), Is.Null);

    [Test]
    public void PartsOfNewerVersionsAreReplaced()
    {
        MonsterLook look = MonsterLook.Read("M1" + new string('z', 2 * MonsterLook.SlotCount + 7));
        Assert.That(Slots.Where(slot => look[slot] != 0), Is.EquivalentTo(Slots.Where(MonsterLook.IsNeeded)));
        Assert.That(MonsterShape.CreateMonster(look).Bounds.height, Is.GreaterThan(200));
    }

    [Test]
    public void EveryCreatureHasItsParts([Values] BossCreature creature)
    {
        var random = new SystemRandom(3);
        foreach (StatusEffectType status in new[] { StatusEffectType.Poison, StatusEffectType.Fire, StatusEffectType.Panic, StatusEffectType.Paralysis, StatusEffectType.Curse })
            for (int i = 0; i < 20; i++)
            {
                MonsterLook look = MonsterMaker.Create(random, new BossIdea { Creature = creature, Status = status });
                Assert.That(look.Second, Is.Not.EqualTo(look.Skin));
                Assert.That(MonsterShape.CreateMonster(look).Bounds.height, Is.InRange(300, 1400));
            }
    }

    [Test]
    public void InventedBossesTellWhatTheyAre()
    {
        var random = new SystemRandom(4);
        for (int i = 0; i < 50; i++)
        {
            BossData boss = BossGenerator.Create(random, 3, out BossIdea idea);
            Assert.That(boss.bossName.Contains("Golem"), Is.EqualTo(idea.Creature == BossCreature.Golem), boss.bossName);
            Assert.That(boss.bossName.Contains("Königin"), Is.EqualTo(idea.Creature == BossCreature.Queen), boss.bossName);
            Assert.That(boss.GetStatusEffects(), Does.Contain(idea.Status));
            MonsterLook look = MonsterMaker.Create(random, idea);
            foreach (BossFormData form in boss.forms)
                Assert.That(MonsterMaker.Change(look, form).Write(), Is.Not.EqualTo(look.Write()));
        }
    }

    [Test]
    public void EveryLandscapeBelongsToABoss()
    {
        foreach (string scene in MonsterLook.Scenes)
        {
            var boss = Resources.Load<BossData>("Bosses/" + scene);
            Assert.That(boss != null && boss.backdrop != null && boss.bannerBackdrop != null, Is.True, scene);
        }
    }
}
