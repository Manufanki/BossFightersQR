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
    [TestCase(Difficulty.Professional, 64)]
    [TestCase(Difficulty.Insane, 77)]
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
    public void ProgressKeepsTheBestVictoryAndCountsEachBossOnce()
    {
        BossData first = Create<BossData>("First"), second = Create<BossData>("Second");
        CampaignData campaign = Create<CampaignData>("Campaign");
        campaign.bosses.Add(new CampaignBoss { boss = first });
        campaign.bosses.Add(new CampaignBoss { boss = second });
        var progress = new CampaignProgress(Prefix);
        Assert.That(progress.GetBestVictory(first), Is.Null);

        progress.RecordVictory(first, Difficulty.Professional);
        progress.RecordVictory(first, Difficulty.Beginner);

        Assert.That(progress.GetBestVictory(first), Is.EqualTo(Difficulty.Professional));
        Assert.That(progress.CountStars(new[] { campaign, campaign }), Is.EqualTo(1));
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
    public void TheLastGroupIsRemembered()
    {
        var store = new PartyStore(Prefix + "Party");
        Assert.That(store.HasParty, Is.False);
        var party = new Party();
        party.SetHero(HeroType.Troll);
        party.SetClass(ClassType.Druid);
        party.SetName("Jörg");
        party.TapSeat(4);
        store.Save(party);

        var restored = new Party();
        new PartyStore(Prefix + "Party").LoadInto(restored);
        PartyMember member = restored.GetMember(4);
        Assert.That((member.name, member.hero, member.heroClass), Is.EqualTo(("Jörg", HeroType.Troll, ClassType.Druid)));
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
