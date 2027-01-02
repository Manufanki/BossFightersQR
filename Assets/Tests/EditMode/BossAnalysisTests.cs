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

    [Test]
    public void ABossWithMoreHealthTakesMoreRounds()
    {
        float Measure(int health) => Analyze(health, damage: 1).Ranks[3].AverageRounds;
        Assert.That(Measure(20), Is.GreaterThanOrEqualTo(1).And.LessThan(Measure(80)));
    }

    // Groups of the usual rank should win or lose before round 7.
    [Test]
    public void TheStandardBossesAreNotTooLong([Values(2, 3, 4)] int heroes)
    {
        foreach (BossData boss in Resources.LoadAll<BossData>("Bosses"))
        {
            var setup = new AnalysisSetup { Boss = boss, Heroes = heroes };
            float rounds = (float)Enumerable.Range(0, 40).Average(fight => BossAnalysis.Play(_cards, setup, Mathf.Max(0, boss.rank - 1), fight, 1).Rounds);
            Assert.That(rounds, Is.LessThan(7), boss.bossName);
        }
    }

    [Test]
    public void ALimitForTheRoundsMakesTheAttacksStronger()
    {
        _boss.maxHP = 100;
        _boss.attacks = new List<BossAttack> { new BossAttack { name = "Hieb", minDamage = 2, maxDamage = 3 } };
        BossBalancer Balance(float mostRounds)
        {
            var balancer = new BossBalancer(_cards, new AnalysisSetup { Boss = _boss }, 2, 0.5f, mostRounds);
            while (!balancer.IsComplete)
                balancer.Run(1);
            return balancer;
        }
        BossBalancer free = Balance(0);
        BossBalancer limited = Balance(free.AverageRounds - 1);

        Assert.That(free.AttackRaise, Is.Zero);
        Assert.That(limited.AttackRaise, Is.Positive);
        Assert.That(limited.Health, Is.LessThan(free.Health));
        Assert.That(limited.AverageRounds, Is.LessThan(free.AverageRounds));
        Assert.That((_boss.maxHP, _boss.attacks[0].maxDamage), Is.EqualTo((100, 3)), "The boss itself stays as it is.");
    }

    [Test]
    public void HeroesChooseTheAnswerThatHurtsLess()
    {
        BossChoiceOption Lose(int health) => new BossChoiceOption
        {
            text = $"{health} Leben", effects = { new BossDamagePlayersEffect { damage = new BossEffectValue { constant = health }, targetMode = BossTargetMode.ActivePlayer } }
        };
        float Measure(int first, int second)
        {
            _boss.modularTriggers = new List<BossTrigger> { new BossRoundTrigger { effects = { new BossChoiceEffect { targetMode = BossTargetMode.AllPlayers, options = { Lose(first), Lose(second) } } } } };
            return Analyze(health: 90, damage: 1).Ranks.Sum(rank => rank.AverageRounds);
        }
        Assert.That(Measure(0, 9), Is.EqualTo(Measure(9, 0)).And.EqualTo(Measure(0, 0)));
    }

    // The simulation moves the cards itself, a real fight leaves them to the players.
    [Test]
    public void ARealFightHasNoCardTable()
    {
        using var game = new GameFixture();
        Assert.That(game.Game.Heroes.CardTable, Is.Null);
    }

    // Otherwise the chances of a campaign would be wrong.
    [Test]
    public void ItemsDecideAboutTheChances()
    {
        CardData item = ScriptableObject.CreateInstance<CardData>();
        item.cardName = item.name = item.qrId = "Donnerbüchse";
        item.description = string.Empty;
        item.isItem = true;
        item.effects.Add(new AttackCardEffect { damageType = DamageType.Ranged, damage = new EffectValue { constant = 40 } });
        _boss.maxHP = 700;
        _boss.attacks = new List<BossAttack> { new BossAttack { name = "Hieb", minDamage = 8, maxDamage = 8 } };
        int Count(params CardData[] items) => Enumerable.Range(0, 10).Count(fight => BossAnalysis.Play(_cards, new AnalysisSetup { Boss = _boss, Items = items }, 0, fight, 1).IsVictory);
        Assert.That(Count(), Is.LessThan(5));
        Assert.That(Count(item), Is.EqualTo(10));
        Object.DestroyImmediate(item);
    }
}
