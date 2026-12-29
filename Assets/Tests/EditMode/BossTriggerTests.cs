using System.Linq;
using NUnit.Framework;

// Boss triggers: when they fire, how often, and that popup text and effect always agree.
public class BossTriggerTests
{
    private static BossEffectValue Value(int amount) => new BossEffectValue { constant = amount };

    private static T With<T>(T trigger, params BossEffect[] effects) where T : BossTrigger
    {
        trigger.effects.AddRange(effects);
        return trigger;
    }

    private static CardEffect[] Attack(DamageType type, int amount) =>
        new CardEffect[] { new AttackCardEffect { damageType = type, damage = new EffectValue { constant = amount } } };

    [TestCase(GamePhase.Planning)]
    [TestCase(GamePhase.Shield)]
    [TestCase(GamePhase.Action)]
    [TestCase(GamePhase.Attack)]
    [TestCase(GamePhase.Status)]
    [TestCase(GamePhase.DropCards)]
    [TestCase(GamePhase.DrawCards)]
    public void RoundTriggerFiresOncePerRoundInItsPhase(GamePhase phase)
    {
        BossTrigger trigger = With(new BossRoundTrigger { phase = phase }, new BossPoisonEffect { tokens = Value(1) });
        using var game = new GameFixture(actionsPerPlayer: 1, triggers: new[] { trigger }, cards: new[] { Attack(DamageType.True, 1) });

        for (int round = 1; round <= 2; round++)
        {
            game.StartActionPhase(1, round);
            game.DismissMessages();
            game.FinishActionPhase(0);
            game.AdvanceTo(GamePhase.Planning, round + 1);
            Assert.That(game.Messages.Count(message => message.Contains("Der Boss erhält 1 Giftmarker.")), Is.EqualTo(round));
        }
    }

    [Test]
    public void ActionPhaseTriggerCanTargetTheStartPlayer()
    {
        BossTrigger trigger = With(new BossRoundTrigger { phase = GamePhase.Action },
            new BossAttackUpEffect { amount = Value(3), targetMode = BossTargetMode.ActivePlayer });
        using var game = new GameFixture(bossDamage: 5, triggers: new[] { trigger });
        game.StartActionPhase(2);

        Assert.That(game.LastMessage, Does.Contain("Spieler 2"));
        game.DismissMessages();
        Assert.That(game.Boss.GetPlannedAttack(game.Player(2)).Damage, Is.EqualTo(8));
        Assert.That(game.Boss.GetPlannedAttack(game.Player(1)).Damage, Is.EqualTo(5));
    }

    [Test]
    public void ShieldBrokenTriggerFiresOncePerRefill()
    {
        BossTrigger trigger = With(new BossShieldBrokenTrigger { shieldType = ShieldType.Melee },
            new BossShieldUpEffect { shieldType = ShieldType.Melee, amount = Value(1) },
            new BossPoisonEffect { tokens = Value(1) });
        using var game = new GameFixture(playerCount: 2, actionsPerPlayer: 1, shield: 2, bossHP: 500,
            triggers: new[] { trigger }, cards: new[] { Attack(DamageType.Melee, 5) });

        for (int round = 1; round <= 3; round++)
        {
            game.StartActionPhase(1, round);
            game.FinishActionPhase(0);
            Assert.That(game.Boss.PoisonTokens, Is.EqualTo(round), "Broken twice, but only one reaction per refill.");
            game.AdvanceTo(GamePhase.Planning, round + 1);
        }
    }

    [Test]
    public void RandomTargetInThePopupIsTheOneThatIsAffected()
    {
        for (int i = 0; i < 25; i++)
        {
            BossTrigger trigger = With(new BossHitReactionTrigger { hitThreshold = 1, popupText = "Revenge!" },
                new BossAttackUpEffect { amount = Value(3), targetMode = BossTargetMode.RandomPlayer },
                new BossDamagePlayersEffect { damage = Value(2), targetMode = BossTargetMode.RandomPlayer });
            using var game = new GameFixture(playerCount: 4, bossDamage: 5, triggers: new[] { trigger }, cards: new[] { Attack(DamageType.True, 1) });
            game.StartActionPhase(1);
            game.Play(0);

            Player hit = game.Game.Players.Single(player => game.Boss.GetPlannedAttack(player).Damage == 8);
            Assert.That(game.LastMessage, Does.StartWith("Revenge!"));
            Assert.That(game.LastMessage, Does.Contain($"für Spieler {hit.PlayerNumber}."));
            Assert.That(game.LastMessage, Does.Contain($"2 Schaden für Spieler {hit.PlayerNumber}."), "One victim per trigger.");
        }
    }

    [Test]
    public void HitReactionRespectsThresholdAndOneShot()
    {
        BossTrigger trigger = With(new BossHitReactionTrigger { hitThreshold = 5, oneShot = true }, new BossPoisonEffect { tokens = Value(1) });
        using var game = new GameFixture(triggers: new[] { trigger },
            cards: new[] { Attack(DamageType.True, 4), Attack(DamageType.True, 5) });
        game.StartActionPhase(1);
        game.Play(0);
        Assert.That(game.Boss.PoisonTokens, Is.Zero);
        game.Play(1);
        game.Play(1);
        Assert.That(game.Boss.PoisonTokens, Is.EqualTo(1));
    }

    [Test]
    public void HealthTriggerFiresOnlyOncePerFight()
    {
        BossTrigger trigger = With(new BossHealthTrigger { hpAtOrBelow = 45, phase = GamePhase.Status }, new BossHealEffect { amount = Value(1) });
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, triggers: new[] { trigger }, cards: new[] { Attack(DamageType.True, 5) });
        game.StartActionPhase(1);
        game.FinishActionPhase(0);
        game.AdvanceTo(GamePhase.Planning, 2);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(46));

        game.StartActionPhase(1, 2);
        game.FinishActionPhase(0);
        game.AdvanceTo(GamePhase.Planning, 3);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(41));
    }
}
