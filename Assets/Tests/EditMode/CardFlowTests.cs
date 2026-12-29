using NUnit.Framework;

// Card effects and turn order as the players experience them.
public class CardFlowTests
{
    private static EffectValue Value(int amount) => new EffectValue { constant = amount };
    private static EffectValue Roll(int min, int max) => new EffectValue { mode = EffectValue.Mode.RandomRange, min = min, max = max };
    private static CardEffect TrueAttack(int amount) => new AttackCardEffect { damageType = DamageType.True, damage = Value(amount) };
    private static CardEffect ExtraTurn(TargetMode mode = TargetMode.OnePlayer) => new ExtraTurnCardEffect { targetMode = mode };
    private static CardEffect[] Card(params CardEffect[] effects) => effects;

    [Test]
    public void PlayingACardConsumesOneActionAndPassesTheTurn()
    {
        using var game = new GameFixture(cards: new[] { Card(TrueAttack(4)) });
        game.StartActionPhase(2);
        game.Play(0);

        Assert.That(game.Boss.CurrentHP, Is.EqualTo(46));
        Assert.That(game.Player(2).ActionsRemaining, Is.EqualTo(2));
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(3)));
    }

    [Test]
    public void ExtraTurnResolvesTargetsCardThenRestOfSourceCard()
    {
        using var game = new GameFixture(cards: new[] { Card(ExtraTurn(), TrueAttack(10)), Card(TrueAttack(1)) });
        game.StartActionPhase(1);
        game.Play(0);
        game.ChoosePlayer(3);

        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(3)));
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(50), "The rest of the source card waits for the extra turn.");

        game.Play(1);

        Assert.That(game.Boss.CurrentHP, Is.EqualTo(39));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2), "The source pays exactly one action.");
        Assert.That(game.Player(3).ActionsRemaining, Is.EqualTo(3), "The extra turn is free for the target.");
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [Test]
    public void ExtraTurnOnOneselfKeepsTheSourceCardAlive()
    {
        using var game = new GameFixture(cards: new[] { Card(ExtraTurn(), TrueAttack(10)), Card(TrueAttack(1)) });
        game.StartActionPhase(1);
        game.Play(0);
        game.ChoosePlayer(1);
        game.Play(1);

        Assert.That(game.Boss.CurrentHP, Is.EqualTo(39));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    // "Improvisieren": the chosen player takes two extra turns.
    [TestCase(1)]
    [TestCase(2)]
    public void TwoExtraTurnEffectsGrantTwoTurnsToTheSamePlayer(int target)
    {
        using var game = new GameFixture(cards: new[] { Card(ExtraTurn(), ExtraTurn(TargetMode.PreviousTarget)), Card(TrueAttack(1)) });
        game.StartActionPhase(1);
        game.Play(0);
        game.ChoosePlayer(target);
        game.Play(1);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(target)), "Second extra turn");
        game.Play(1);

        Assert.That(game.Boss.CurrentHP, Is.EqualTo(48));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
        Assert.That(game.Player(2).ActionsRemaining, Is.EqualTo(3));
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [Test]
    public void ExtraTurnsCanBeNested()
    {
        using var game = new GameFixture(cards: new[] { Card(ExtraTurn(), TrueAttack(10)), Card(TrueAttack(1)) });
        game.StartActionPhase(1);
        game.Play(0);
        game.ChoosePlayer(2);
        game.Play(0);
        game.ChoosePlayer(3);
        game.Play(1);

        Assert.That(game.Boss.CurrentHP, Is.EqualTo(29));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
        Assert.That(game.Player(2).ActionsRemaining, Is.EqualTo(3));
        Assert.That(game.Player(3).ActionsRemaining, Is.EqualTo(3));
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [Test]
    public void LightningInsideAnExtraTurnExtendsThatTurn()
    {
        using var game = new GameFixture(cards: new[]
        {
            Card(ExtraTurn(), TrueAttack(10)), Card(new LightningCardEffect()), Card(TrueAttack(1))
        });
        game.StartActionPhase(1);
        game.Play(0);
        game.ChoosePlayer(3);
        game.Play(1);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(3)));
        game.Play(2);

        Assert.That(game.Boss.CurrentHP, Is.EqualTo(39));
        Assert.That(game.Player(3).ActionsRemaining, Is.EqualTo(3));
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [Test]
    public void LightningKeepsTheTurnWithoutCostingAnAction()
    {
        using var game = new GameFixture(cards: new[] { Card(new LightningCardEffect()), Card(TrueAttack(1)) });
        game.StartActionPhase(1);
        game.Play(0);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(1)));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(3));
        game.Play(1);
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(2)));
    }

    [Test]
    public void TheActionPhaseEndsWhenAllActionsAreUsed()
    {
        using var game = new GameFixture(playerCount: 2, actionsPerPlayer: 2, cards: new[] { Card(TrueAttack(1)) });
        game.StartActionPhase(1);
        game.FinishActionPhase(0);

        Assert.That(game.Boss.CurrentHP, Is.EqualTo(46));
    }

    [Test]
    public void ProtectionAppliesTheAnnouncedAmount()
    {
        for (int i = 0; i < 25; i++)
        {
            using var game = new GameFixture(bossDamage: 1000, cards: new[]
            {
                Card(new ProtectionCardEffect { protection = Roll(1, 500) })
            });
            game.StartActionPhase(1);
            game.Play(0);
            string announced = game.LastMessage;
            game.ChoosePlayer(2);

            int applied = 1000 - game.Boss.GetPlannedAttack(game.Player(2)).Damage;
            Assert.That(announced, Does.Contain($"um {applied}."));
        }
    }

    [Test]
    public void ProtectionReducesOnlyTheChosenPlayersAttack()
    {
        using var game = new GameFixture(bossDamage: 5, cards: new[] { Card(new ProtectionCardEffect { protection = Value(5) }) });
        game.StartActionPhase(1);
        game.Play(0);
        game.ChoosePlayer(2);

        Assert.That(game.Boss.GetPlannedAttack(game.Player(2)).Damage, Is.Zero);
        Assert.That(game.Boss.GetPlannedAttack(game.Player(2)).StatusEffect, Is.EqualTo(StatusEffectType.None));
        Assert.That(game.Boss.GetPlannedAttack(game.Player(1)).Damage, Is.EqualTo(5));
    }

    [Test]
    public void SupportOnlyWorksAfterAMatchingAttack()
    {
        using var game = new GameFixture(cards: new[]
        {
            Card(new SupportCardEffect { damageType = DamageType.Melee, damage = Value(3) }),
            Card(new AttackCardEffect { damageType = DamageType.Melee, damage = Value(2) })
        });
        game.StartActionPhase(1);
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(50));
        game.Play(1);
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(45));
    }

    [Test]
    public void AttackBoostRaisesOnlyTheNextAttackOfThatPlayer()
    {
        using var game = new GameFixture(playerCount: 1, cards: new[]
        {
            Card(new AttackBoostCardEffect { boost = Value(4) }), Card(TrueAttack(1))
        });
        game.StartActionPhase(1);
        game.Play(0);
        game.Play(1);
        game.Play(1);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(44));
    }

    [Test]
    public void CardsAreRefusedBeforeAStartPlayerIsChosen()
    {
        using var game = new GameFixture(actionsPerPlayer: 1, cards: new[] { Card(TrueAttack(1)) });
        game.StartActionPhase(1);
        game.FinishActionPhase(0);
        game.AdvanceTo(GamePhase.Action, round: 2);

        Assert.That(game.Scan(0), Is.False);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(47));
    }
    [Test]
    public void NegativeDrawsPutHandCardsBack()
    {
        using var game = new GameFixture(cards: new[]
        {
            Card(new DrawCardEffect { cardsToDraw = Value(-1), targetMode = TargetMode.AllPlayers })
        });
        game.StartActionPhase(1);
        game.Play(0);
        Assert.That(game.Messages, Has.Some.EqualTo("Alle Helden: 1 Karte aus der Hand auf den Nachziehstapel legen."));
    }
}
