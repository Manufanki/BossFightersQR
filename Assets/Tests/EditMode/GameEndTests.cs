using NUnit.Framework;

// The fight ends as soon as the boss has no HP left.
public class GameEndTests
{
    private static CardEffect TrueAttack(int amount) =>
        new AttackCardEffect { damageType = DamageType.True, damage = new EffectValue { constant = amount } };

    [Test]
    public void DefeatingTheBossEndsTheFight()
    {
        var revenge = new BossHitReactionTrigger { hitThreshold = 1 };
        revenge.effects.Add(new BossHealEffect { amount = new BossEffectValue { constant = 20 } });
        using var game = new GameFixture(bossHP: 10, triggers: new BossTrigger[] { revenge },
            cards: new[] { new[] { TrueAttack(10), TrueAttack(1) }, new[] { TrueAttack(1) } });
        game.StartActionPhase(1);
        game.Play(0);

        Assert.That(game.Game.Outcome, Is.EqualTo(GameOutcome.Victory));
        Assert.That(game.LastMessage, Does.Contain("Ihr habt gewonnen"));
        Assert.That(game.Boss.CurrentHP, Is.Zero, "The boss must not react after its defeat.");
        Assert.That(game.Scan(1), Is.False);
        Assert.That(game.Game.Dialogs.HasActiveMessagePopup, Is.False);
        for (int i = 0; i < 5; i++)
            game.Tick();
        Assert.That(game.Game.CurrentPhase, Is.EqualTo(GamePhase.Action));
    }

    [Test]
    public void PoisonCanDefeatTheBoss()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossHP: 3, cards: new[]
        {
            new CardEffect[] { new AttackCardEffect { damageType = DamageType.Poison, damage = new EffectValue { constant = 3 } } }
        });
        game.StartActionPhase(1);
        game.FinishActionPhase(0);
        game.AdvanceTo(GamePhase.Status);
        game.Game.DismissPhasePopup();
        game.DismissMessages();

        Assert.That(game.Game.Outcome, Is.EqualTo(GameOutcome.Victory));
        Assert.That(game.Game.CurrentPhase, Is.EqualTo(GamePhase.Status));
    }

    [TestCase(GamePhase.Planning)]
    [TestCase(GamePhase.Action)]
    public void PlayersCanReportTheirDefeatAtAnyTime(GamePhase phase)
    {
        using var game = new GameFixture(cards: new[] { new[] { TrueAttack(1) } });
        game.AdvanceTo(phase);
        game.Game.ReportDefeat();

        Assert.That(game.Game.Outcome, Is.EqualTo(GameOutcome.Defeat));
        Assert.That(game.Game.Dialogs.HasActivePhasePopup, Is.False);
        Assert.That(game.Game.Dialogs.IsSelectingPlayer, Is.False);
        game.DismissMessages();
        game.ClickPlayer(1);
        for (int i = 0; i < 5; i++)
            game.Tick();
        Assert.That(game.Game.CurrentPhase, Is.EqualTo(phase));
        Assert.That(game.Scan(0), Is.False);
    }

    // Shields and attacks appear together in phase 1 of every round and vanish after the attack.
    [Test]
    public void ThePlanAppearsInEveryPlanningPhase()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 5, shield: 2,
            cards: new[] { new CardEffect[] { new AttackCardEffect { damageType = DamageType.Melee, damage = new EffectValue { constant = 1 } } } });

        for (int round = 1; round <= 2; round++)
        {
            game.AdvanceTo(GamePhase.Planning, round);
            Assert.That(game.Game.IsPlanVisible, Is.False);
            game.Game.DismissPhasePopup();
            Assert.That(game.Game.IsPlanVisible, Is.True);
            Assert.That(game.Boss.GetShield(ShieldType.Melee), Is.EqualTo(2));
            Assert.That(game.Boss.GetPlannedAttack(game.Player(1)).Damage, Is.EqualTo(5));

            game.StartActionPhase(1, round);
            game.FinishActionPhase(0);
            Assert.That(game.Game.IsPlanVisible, Is.True);
            Assert.That(game.Boss.GetShield(ShieldType.Melee), Is.EqualTo(1));
            game.AdvanceTo(GamePhase.Status, round);
            Assert.That(game.Game.IsPlanVisible, Is.False);
        }
    }

    [Test]
    public void TheFirstOutcomeCounts()
    {
        using var game = new GameFixture(bossHP: 1, cards: new[] { new[] { TrueAttack(1) } });
        game.StartActionPhase(1);
        game.Play(0);
        game.Game.ReportDefeat();

        Assert.That(game.Game.Outcome, Is.EqualTo(GameOutcome.Victory));
    }
}
