using System;
using System.Linq;
using NUnit.Framework;

// Damage and shield rules of the boss, and rules every trigger and effect type must follow.
public class BossRuleTests
{
    private static BossController Boss(int hp, int shield)
    {
        var data = UnityEngine.ScriptableObject.CreateInstance<BossData>();
        data.maxHP = hp;
        data.initialShields = new BossShieldSet { melee = shield, ranged = shield + 1, magic = shield + 2 };
        var boss = new BossController(new SystemRandom(1));
        boss.Initialize(data);
        boss.ResetShields();
        return boss;
    }

    [TestCase(DamageType.Melee, 5, 0, 18)]
    [TestCase(DamageType.Ranged, 5, 0, 19)]
    [TestCase(DamageType.Magic, 5, 0, 20)]
    [TestCase(DamageType.True, 5, 0, 15)]
    [TestCase(DamageType.Poison, 5, 5, 20)]
    public void DamageHitsShieldThenHP(DamageType type, int amount, int expectedPoison, int expectedHP)
    {
        BossController boss = Boss(20, 3);
        boss.TakeDamage(amount, type);

        Assert.That(boss.CurrentHP, Is.EqualTo(expectedHP));
        Assert.That(boss.PoisonTokens, Is.EqualTo(expectedPoison));
    }

    [Test]
    public void BreakingAShieldIsReportedOnce()
    {
        BossController boss = Boss(20, 3);
        int broken = 0;
        boss.OnShieldDestroyed += (type, mark) => broken++;
        boss.TakeDamage(3, DamageType.Melee);
        boss.TakeDamage(3, DamageType.Melee);

        Assert.That(broken, Is.EqualTo(1));
    }

    [Test]
    public void ShieldTypesKeepTheNumbersStoredInAssets()
    {
        Assert.That(ShieldSet.AllTypes.Select(type => (int)type), Is.EqualTo(new[] { 0, 1, 2 }));
        Assert.That(ShieldSet.AllTypes.Select(type => type.ToString()), Is.EqualTo(new[] { "Melee", "Ranged", "Magic" }));
    }

    [Test]
    public void TypesStoredInAssetsAreSerializable()
    {
        Type[] bases = { typeof(CardEffect), typeof(BossEffect), typeof(BossTrigger) };
        Type[] types = typeof(GameSession).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && bases.Any(b => b.IsAssignableFrom(type))).ToArray();

        Assert.That(types, Is.Not.Empty);
        Assert.That(types.Where(type => !type.IsSerializable), Is.Empty);
        Assert.That(types.Where(type => type.GetConstructor(Type.EmptyTypes) == null), Is.Empty);
    }

    [TestCase(BossTriggerTiming.EvenRounds, 1, false)]
    [TestCase(BossTriggerTiming.EvenRounds, 2, true)]
    [TestCase(BossTriggerTiming.OddRounds, 3, true)]
    [TestCase(BossTriggerTiming.SpecificRound, 3, false)]
    [TestCase(BossTriggerTiming.SpecificRound, 4, true)]
    [TestCase(BossTriggerTiming.EveryRound, 1, false)]
    [TestCase(BossTriggerTiming.EveryRound, 2, true)]
    public void RoundTriggerRespectsTiming(BossTriggerTiming timing, int round, bool expected)
    {
        var trigger = new BossRoundTrigger
        {
            timing = timing,
            specificRound = 4,
            fromRound = timing == BossTriggerTiming.EveryRound ? 2 : 1,
            phase = GamePhase.Status
        };
        var state = new BattleState(round, 10);

        Assert.That(trigger.Matches(new PhaseEnteredEvent(GamePhase.Status), state), Is.EqualTo(expected));
        Assert.That(trigger.Matches(new PhaseEnteredEvent(GamePhase.Attack), state), Is.False);
    }
}
