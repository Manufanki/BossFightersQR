using NUnit.Framework;

// Showing the next card confirms simple messages, and boss messages carry their symbol.
public class NextCardTests
{
    private static CardEffect[] Attack(int damage) =>
        new CardEffect[] { new AttackCardEffect { damageType = DamageType.Melee, damage = new EffectValue { constant = damage } } };

    [Test]
    public void TheNextCardConfirmsTheResultOfTheLastOne()
    {
        using var game = new GameFixture(cards: new[] { Attack(4) });
        game.StartActionPhase();
        game.Scan(0);
        Assert.That(game.Game.Dialogs.HasActiveMessagePopup, Is.True);
        Assert.That(game.Game.IsWaitingForCard, Is.True);

        Assert.That(game.Game.ContinueToNextCard(), Is.True);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(46));
        Assert.That(game.Game.CurrentPlayer, Is.EqualTo(game.Player(2)));
        Assert.That(game.Scan(0), Is.True);
    }

    [Test]
    public void ABossReactionHasToBeConfirmed()
    {
        var trigger = new BossHitReactionTrigger { triggerName = "Gegenschlag", hitThreshold = 4 };
        using var game = new GameFixture(cards: new[] { Attack(4) }, triggers: new BossTrigger[] { trigger });
        game.StartActionPhase();
        game.Scan(0);
        Assert.That(game.Game.ContinueToNextCard(), Is.False);
        Assert.That(game.Game.Dialogs.ActiveMessageTitle, Is.EqualTo("Gegenschlag"));
        Assert.That(game.Game.Dialogs.ActiveSymbol, Is.EqualTo(BossSymbol.Reaction));
        Assert.That(game.Game.IsWaitingForCard, Is.False);
        Assert.That(game.Game.ContinueToNextCard(), Is.False);

        game.Game.DismissMessagePopup();
        Assert.That(game.Game.CanScanCard, Is.True);
    }

    [Test]
    public void AChoiceIsNotPassedOver()
    {
        using var game = new GameFixture(cards: new[]
        {
            new CardEffect[] { new ProtectionCardEffect { protection = new EffectValue { constant = 1 } } }
        });
        game.StartActionPhase();
        game.Scan(0);
        Assert.That(game.Game.IsWaitingForCard, Is.False);
        Assert.That(game.Game.ContinueToNextCard(), Is.False);
        Assert.That(game.Game.Dialogs.HasActiveMessagePopup, Is.True, "The prompt stays.");
    }

    [Test]
    public void NoCardIsPlayedAfterTheLastAction()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, cards: new[] { Attack(4) });
        game.StartActionPhase();
        game.Scan(0);
        Assert.That(game.Game.ContinueToNextCard(), Is.False);
        Assert.That(game.Scan(0), Is.False);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(46));
        game.Tick();
        Assert.That(game.Game.CurrentPhase, Is.EqualTo(GamePhase.Attack));
        game.Game.DismissPhasePopup();
        Assert.That(game.Game.Dialogs.ActiveSymbol, Is.EqualTo(BossSymbol.Attack));
    }

    [Test]
    public void ACardThatHadToWaitCountsAgain()
    {
        var filter = new ScannedCodeFilter();
        Assert.That(filter.IsNew("a", 10), Is.True);
        filter.Forget();
        filter.KeepIfStillThere("a", 10.5f);
        Assert.That(filter.IsNew("a", 11), Is.True);
    }
}
