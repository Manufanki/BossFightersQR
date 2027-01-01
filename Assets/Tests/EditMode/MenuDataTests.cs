using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Difficulty, campaign data and everything the menu remembers on the device.
public class MenuDataTests
{
    private const string Prefix = "Tests.Menu.";
    private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

    [TearDown]
    public void CleanUp()
    {
        foreach (ScriptableObject asset in _assets)
        {
            PlayerPrefs.DeleteKey(Prefix + asset.name);
            Object.DestroyImmediate(asset);
        }
        _assets.Clear();
        PlayerPrefs.DeleteKey(Prefix + "Cards");
        PlayerPrefs.DeleteKey(Prefix + "Party");
        PlayerPrefs.DeleteKey(Prefix + "Groups");
    }

    private T Create<T>(string name) where T : ScriptableObject
    {
        T asset = ScriptableObject.CreateInstance<T>();
        asset.name = name;
        _assets.Add(asset);
        return asset;
    }

    [TestCase(Difficulty.Beginner, 41)]
    [TestCase(Difficulty.Advanced, 51)]
    [TestCase(Difficulty.Professional, 59)]
    [TestCase(Difficulty.Insane, 66)]
    public void DifficultyChangesTheHealthOfTheBoss(Difficulty difficulty, int expected)
    {
        BossData data = Create<BossData>("Boss");
        data.maxHP = 51;
        Assert.That(data.GetMaxHP(difficulty), Is.EqualTo(expected));

        var session = new GameSession(new GameSetup
        {
            Boss = data, Difficulty = difficulty, Players = new[] { new Player(1) }, Cards = new CardData[0]
        });
        Assert.That((session.Boss.CurrentHP, session.Boss.MaxHP), Is.EqualTo((expected, expected)));
    }

    [Test]
    public void ABossListsTheTokensOfItsAttacksAndTriggers()
    {
        BossData data = Create<BossData>("Boss");
        Assert.That(data.GetStatusEffects(), Is.Empty);
        data.modularTriggers.Add(new BossRoundTrigger { effects = { new BossStatusPlayersEffect { statusEffect = StatusEffectType.Poison } } });
        data.attacks.Add(new BossAttack { statusEffect = StatusEffectType.Poison });
        data.attacks.Add(new BossAttack());
        Assert.That(data.GetStatusEffects(), Is.EqualTo(new[] { StatusEffectType.Poison }));
    }

    [Test]
    public void AGroupKeepsItsBestVictoryAndRisesToTheRankOfTheBoss()
    {
        BossData third = Create<BossData>("Third"), first = Create<BossData>("First");
        third.rank = 3;
        first.rank = 1;
        var group = new HeroGroup();
        Assert.That(group.GetBestVictory(third), Is.Null);

        group.RecordVictory(third, Difficulty.Professional);
        group.RecordVictory(third, Difficulty.Beginner);
        group.RecordVictory(first, Difficulty.Beginner);

        Assert.That(group.GetBestVictory(third), Is.EqualTo(Difficulty.Professional));
        Assert.That(group.rank, Is.EqualTo(3), "An easier boss never lowers the rank.");
    }

    [TestCase(-1, 0)]
    [TestCase(4, 4)]
    [TestCase(11, HeroGroup.MaxRank)]
    public void TheRankStaysInItsRange(int rank, int expected)
    {
        var group = new HeroGroup();
        group.SetRank(rank);
        Assert.That(group.rank, Is.EqualTo(expected));
    }

    [Test]
    public void ScannedHeroCardsAreRememberedAndCanBeCorrected()
    {
        var store = new HeroCardStore(Prefix + "Cards");
        Assert.That(store.TryGet("a", out _, out _), Is.False);
        store.Learn("a", HeroType.Elf);
        store.Learn("b", ClassType.Mage);
        store.Learn("c", HeroType.Elf);

        var reloaded = new HeroCardStore(Prefix + "Cards");
        Assert.That(reloaded.TryGet("a", out _, out _), Is.False);
        Assert.That(reloaded.TryGet("b", out HeroType hero, out ClassType heroClass), Is.True);
        Assert.That((hero, heroClass), Is.EqualTo((HeroType.All, ClassType.Mage)));
        Assert.That(reloaded.TryGet("c", out hero, out _), Is.True);
        Assert.That(hero, Is.EqualTo(HeroType.Elf));
    }

    [Test]
    public void SeveralGroupsAreRememberedWithTheirOwnHeroesAndRank()
    {
        var store = new GroupStore(Prefix + "Groups");
        Assert.That(store.Active, Is.Null);
        HeroGroup first = store.Create();
        first.members.Add(new PartyMember { seat = 4, name = "Jörg", hero = HeroType.Troll, heroClass = ClassType.Druid });
        first.SetRank(5);
        HeroGroup second = store.Create();
        Assert.That(new[] { first.name, second.name }, Is.EqualTo(new[] { "Gruppe 1", "Gruppe 2" }));
        store.Activate(first);

        var reloaded = new GroupStore(Prefix + "Groups");
        Assert.That(reloaded.Groups.Select(group => (group.name, group.rank)), Is.EqualTo(new[] { ("Gruppe 1", 5), ("Gruppe 2", 0) }));
        Assert.That(reloaded.Active.id, Is.EqualTo(first.id));
        PartyMember member = reloaded.Active.members.Single();
        Assert.That((member.seat, member.name, member.hero, member.heroClass), Is.EqualTo((4, "Jörg", HeroType.Troll, ClassType.Druid)));

        reloaded.Delete(reloaded.Active);
        Assert.That(new GroupStore(Prefix + "Groups").Active.id, Is.EqualTo(second.id));
    }

    [Test]
    public void ThePartyFromBeforeTheGroupsBecomesTheFirstGroupOnce()
    {
        BossData boss = Create<BossData>("Boss");
        boss.rank = 2;
        PlayerPrefs.SetString(Prefix + "Party", "{\"members\":[{\"seat\":1,\"name\":\"Lisa\",\"hero\":2,\"heroClass\":2,\"isHeroUpgraded\":true}]}");
        PlayerPrefs.SetInt(Prefix + "Boss", (int)Difficulty.Insane + 1);

        OldSaveImport.Run(new GroupStore(Prefix + "Groups"), new[] { boss }, Prefix + "Party", Prefix);
        OldSaveImport.Run(new GroupStore(Prefix + "Groups"), new[] { boss }, Prefix + "Party", Prefix);

        HeroGroup group = new GroupStore(Prefix + "Groups").Groups.Single();
        Assert.That((group.rank, group.members.Single().name), Is.EqualTo((2, "Lisa")));
        Assert.That(group.GetBestVictory(boss), Is.EqualTo(Difficulty.Insane));
    }

    [Test]
    public void EveryCampaignInTheProjectIsComplete()
    {
        CampaignLibrary library = AssetDatabase.LoadAssetAtPath<CampaignLibrary>("Assets/Resources/Campaigns/_CampaignLibrary.asset");
        Assert.That(library.campaigns, Is.Not.Empty.And.None.Null);
        foreach (CampaignData campaign in library.campaigns)
        {
            Assert.That(campaign.title, Is.Not.Empty);
            Assert.That(campaign.banner, Is.Not.Null, campaign.title);
            Assert.That(campaign.bosses, Is.Not.Empty, campaign.title);
            Assert.That(campaign.bosses.Select(entry => entry.boss), Has.None.Null, campaign.title);
        }
    }
}
