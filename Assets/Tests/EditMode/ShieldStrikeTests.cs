using NUnit.Framework;

// Shield Strike with rolled damage, poison on break, and suppressed boss reactions.
public class ShieldStrikeTests
{
    private static GameFixture Strike(ShieldStrikeCardEffect strike, int shield, params BossTrigger[] triggers)
    {
        var game = new GameFixture(shield: shield, triggers: triggers, cards: new[] { new CardEffect[] { strike } });
        game.StartActionPhase(1);
        game.Play(0);
        return game;
    }

    [Test]
    public void AppliesTheAnnouncedAmount()
    {
        for (int i = 0; i < 25; i++)
        {
            using GameFixture game = Strike(new ShieldStrikeCardEffect
            {
                damage = new EffectValue { mode = EffectValue.Mode.RandomRange, min = 1, max = 500 }
            }, 1000);
            string announced = game.LastMessage;
            game.ChooseShield(ShieldType.Ranged);

            Assert.That(announced, Does.Contain($"by {1000 - game.Boss.GetShield(ShieldType.Ranged)}."));
        }
    }

    [Test]
    public void BreakingTheShieldAddsPoisonAndNeverHitsHP()
    {
        using GameFixture game = Strike(new ShieldStrikeCardEffect
        {
            damage = new EffectValue { constant = 5 },
            poisonOnBreak = new EffectValue { constant = 2 }
        }, 3);
        game.ChooseShield(ShieldType.Melee);

        Assert.That(game.Boss.GetShield(ShieldType.Melee), Is.Zero);
        Assert.That(game.Boss.PoisonTokens, Is.EqualTo(2));
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(50));
    }

    [TestCase(true, 50)]
    [TestCase(false, 55)]
    public void SuppressedStrikeDoesNotFireTheShieldTrigger(bool suppress, int expectedPlayerOneAttack)
    {
        var trigger = new BossShieldBrokenTrigger { shieldType = ShieldType.Melee };
        trigger.effects.Add(new BossAttackUpEffect { amount = new BossEffectValue { constant = 5 } });
        using var game = new GameFixture(shield: 3, bossDamage: 50, triggers: new BossTrigger[] { trigger }, cards: new[]
        {
            new CardEffect[] { new ShieldStrikeCardEffect { damage = new EffectValue { constant = 3 }, suppressShieldTrigger = suppress } }
        });
        game.StartActionPhase(1);
        game.Play(0);
        game.ChooseShield(ShieldType.Melee);

        Assert.That(game.Boss.GetPlannedAttack(game.Player(1)).Damage, Is.EqualTo(expectedPlayerOneAttack));
    }
}
