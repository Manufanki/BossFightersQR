using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BossAnalysisTests
{
    private CardData _pass;
    private BossData _boss;
    private SimulationCards _cards;

    [SetUp]
    public void SetUp()
    {
        _pass = ScriptableObject.CreateInstance<CardData>();
        _boss = ScriptableObject.CreateInstance<BossData>();
        _boss.bossName = "Eigener Boss";
        _cards = new SimulationCards(
            AssetDatabase.LoadAssetAtPath<CardDatabase>("Assets/Resources/Cards/_CardDatabase.asset").Cards,
            Resources.LoadAll<HeroCardData>("HeroCards"),
            AssetDatabase.LoadAssetAtPath<ReferenceCardDatabase>("Assets/Resources/ReferenceCards/_ReferenceCardDatabase.asset").Curses, _pass);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_pass);
        Object.DestroyImmediate(_boss);
    }

    private BossAnalysis Analyze(int health, int damage, int seed = 1)
    {
        _boss.maxHP = health;
        _boss.attacks = new List<BossAttack> { new BossAttack { name = "Hieb", minDamage = damage, maxDamage = damage } };
        var analysis = new BossAnalysis(_cards, new AnalysisSetup { Boss = _boss }, seed);
        for (int i = 0; i < 8 * analysis.Ranks.Count; i++)
            analysis.PlayNext();
        return analysis;
    }

    [Test]
    public void EveryLootRankHasFiveCards() =>
        Assert.That(Enumerable.Range(1, HeroGroup.MaxRank).Select(rank => _cards.Loot[rank].Length), Has.All.EqualTo(5));

    [Test]
    public void WeakBossesAreEasyAndStrongOnesHopeless()
    {
        Assert.That(Analyze(health: 5, damage: 1).Ranks.Select(rank => rank.Verdict), Has.All.EqualTo(BossVerdict.TooEasy));

        BossAnalysis strong = Analyze(health: 900, damage: 30);
        Assert.That(strong.Ranks.Select(rank => rank.Verdict), Has.All.EqualTo(BossVerdict.Hopeless));
        Assert.That(strong.EasiestStart, Is.Null);
    }

    [Test]
    public void EveryRankPlaysTheSameNumberOfFights() =>
        Assert.That(Analyze(health: 60, damage: 5).Ranks.Select(rank => rank.Fights), Has.All.EqualTo(8));

    [Test]
    public void TheSameSeedGivesTheSameResult() =>
        Assert.That(Analyze(70, 6, seed: 5).Ranks.Select(rank => rank.Wins), Is.EqualTo(Analyze(70, 6, seed: 5).Ranks.Select(rank => rank.Wins)));

    // The simulation moves the cards itself, a real fight leaves them to the players.
    [Test]
    public void ARealFightHasNoCardTable()
    {
        using var game = new GameFixture();
        Assert.That(game.Game.Heroes.CardTable, Is.Null);
    }
}
