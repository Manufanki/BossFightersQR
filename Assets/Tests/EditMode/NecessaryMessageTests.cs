using System.Collections.Generic;
using NUnit.Framework;

// The setting that leaves out messages whose content the screen shows anyway.
public class NecessaryMessageTests
{
    private static readonly CardEffect[] Attack = { new AttackCardEffect { damageType = DamageType.Melee, damage = new EffectValue { constant = 4 } } };

    [Test]
    public void AnAttackNeedsNoConfirmation()
    {
        using var game = new GameFixture(onlyNecessaryMessages: true, cards: new[] { Attack });
        game.StartActionPhase();
        game.Messages.Clear();

        Assert.That(game.Scan(0), Is.True);
        Assert.That(game.Messages, Is.Empty);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(46));
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2));
        Assert.That(game.Game.CurrentPlayer, Is.EqualTo(game.Player(2)));
        Assert.That(game.Game.CanScanCard, Is.True);
    }

    [Test]
    public void ARoundStopsOnlyWhereThePlayersHaveToAct()
    {
        using var game = new GameFixture(playerCount: 1, onlyNecessaryMessages: true, cards: new[] { Attack });
        var phases = new List<GamePhase> { game.Game.Dialogs.ActivePopupPhase };
        game.Game.Dialogs.OnPhasePopupRequested += (phase, text) => phases.Add(phase);
        game.StartActionPhase();
        for (int i = 0; i < 3; i++)
            game.Play(0);
        game.Messages.Clear();
        game.Tick();
        game.AdvanceTo(GamePhase.DrawCards);
        Assert.That(game.Game.Dialogs.ActivePopupText, Does.StartWith("Alle Marker").And.Contain("Legt ab").And.Contain("Füllt eure Hand"));
        game.AdvanceTo(GamePhase.Action, 2);

        Assert.That(phases, Is.EqualTo(new[] { GamePhase.Planning, GamePhase.Action, GamePhase.DrawCards, GamePhase.Action }));
        Assert.That(game.Messages, Has.Count.EqualTo(1).And.Some.Contains("erleidet 5 Schaden"));
        Assert.That(game.Boss.GetPlannedAttack(game.Player(1)), Is.Not.Null, "The boss has to plan without the popup of phase 1.");
    }

    [Test]
    public void ProtectionAsksOnlyForTheHeroAndABlockedAttackIsSilent()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, onlyNecessaryMessages: true, cards: new[]
        {
            new CardEffect[] { new ProtectionCardEffect { protection = new EffectValue { constant = 5 } } }
        });
        game.StartActionPhase();
        game.Messages.Clear();
        game.Scan(0);
        Assert.That(game.Game.Dialogs.IsSelectingPlayer, Is.True);
        Assert.That(game.Game.Dialogs.SelectionPrompt, Does.Contain("sinkt um 5"));

        game.ChoosePlayer(1);
        game.Tick();
        game.AdvanceTo(GamePhase.DrawCards);
        Assert.That(game.Messages, Is.Empty);
    }

    [Test]
    public void AbilitiesOfTheBossAreAlwaysAnnounced()
    {
        var trigger = new BossHitReactionTrigger { triggerName = "Gegenschlag", hitThreshold = 4 };
        trigger.effects.Add(new BossInstructionEffect { text = "Legt eine Karte ab." });
        using var game = new GameFixture(onlyNecessaryMessages: true, triggers: new BossTrigger[] { trigger }, cards: new[] { Attack });
        game.StartActionPhase();
        game.Scan(0);
        Assert.That(game.Game.Dialogs.HasActiveMessagePopup, Is.True);
        Assert.That(game.Game.CanScanCard, Is.False);
    }

    [Test]
    public void ACardInFrontOfTheCameraIsPlayedOnce()
    {
        var filter = new ScannedCodeFilter();
        Assert.That(filter.IsNew("a", 10), Is.True);
        Assert.That(filter.IsNew("a", 11.5f), Is.False);
        Assert.That(filter.IsNew("a", 13), Is.False, "It never left.");
        Assert.That(filter.IsNew("b", 13.1f), Is.True);
        Assert.That(filter.IsNew("b", 16), Is.True, "It was put away and came back.");
    }

    [Test]
    public void ACardLyingThereDuringAMessageDoesNotCountAgain()
    {
        var filter = new ScannedCodeFilter();
        filter.IsNew("a", 10);
        for (float time = 10.5f; time < 20; time += 0.5f)
            filter.KeepIfStillThere("a", time);
        Assert.That(filter.IsNew("a", 20), Is.False);
        filter.KeepIfStillThere("b", 21);
        Assert.That(filter.IsNew("a", 23), Is.True, "Another card took its place for long enough.");
    }
}
