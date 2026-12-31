using System.Linq;
using NUnit.Framework;

// Hero health and tokens: applied by the app in automatic mode, left to the players otherwise.
public class HeroTrackingTests
{
    private const int Full = Player.DefaultMaxHealth;

    private static EffectValue Value(int amount) => new EffectValue { constant = amount };
    private static CardEffect Heal(int amount, TargetMode mode) => new HealCardEffect { healing = Value(amount), targetMode = mode };
    private static CardEffect Attack(int amount) => new AttackCardEffect { damageType = DamageType.True, damage = Value(amount) };
    private static CardEffect[] Card(params CardEffect[] effects) => effects;

    // Plays the round until the popups of the given phase are closed.
    private static void FinishPhase(GameFixture game, GamePhase phase)
    {
        game.AdvanceTo(phase);
        game.Game.DismissPhasePopup();
        game.DismissMessages();
    }

    [Test]
    public void BossAttacksAndPoisonHurtTheHeroes()
    {
        using var game = new GameFixture(playerCount: 2, actionsPerPlayer: 1, bossDamage: 5, trackHeroes: true,
            cards: new[] { Card(Attack(1)) });
        game.StartActionPhase();
        game.FinishActionPhase(0);
        FinishPhase(game, GamePhase.Attack);

        Assert.That(game.Game.Players.Select(player => player.Health), Is.All.EqualTo(Full - 5));
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Poison), Is.EqualTo(1));

        FinishPhase(game, GamePhase.Status);
        Assert.That(game.LastMessage, Does.Contain("Spieler 2 erleidet 1 Schaden durch Gift"));
        Assert.That(game.Player(1).Health, Is.EqualTo(Full - 6));
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Poison), Is.EqualTo(1), "Poison stays until it is removed.");
    }

    [Test]
    public void ABlockedAttackHasNoEffect()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 5, trackHeroes: true,
            cards: new[] { Card(new ProtectionCardEffect { protection = Value(5), targetMode = TargetMode.ActivePlayer }) });
        game.StartActionPhase();
        game.Play(0);
        game.ChoosePlayer(1);
        FinishPhase(game, GamePhase.Attack);

        Assert.That(game.Player(1).Health, Is.EqualTo(Full));
        Assert.That(game.Player(1).GetTokens(StatusEffectType.Poison), Is.Zero);
    }

    [Test]
    public void NothingIsTrackedInManualMode()
    {
        using var game = new GameFixture(playerCount: 1, actionsPerPlayer: 1, bossDamage: 1000,
            cards: new[] { Card(Heal(-5, TargetMode.OnePlayer)) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.LastMessage, Does.Contain("Ein Held eurer Wahl: 5 Leben verlieren"));
        Assert.That(game.Game.Dialogs.IsSelectingPlayer, Is.False);
        FinishPhase(game, GamePhase.Attack);
        FinishPhase(game, GamePhase.Status);

        Assert.That(game.Player(1).Health, Is.EqualTo(Full));
        Assert.That(game.Messages, Has.None.Contains("durch Gift"));
        Assert.That(game.Game.IsGameOver, Is.False);
    }

    [Test]
    public void ADefeatedHeroEndsTheFight()
    {
        using var game = new GameFixture(playerCount: 2, actionsPerPlayer: 1, bossDamage: 1000, trackHeroes: true,
            cards: new[] { Card(Attack(1)) });
        game.StartActionPhase();
        game.FinishActionPhase(0);
        FinishPhase(game, GamePhase.Attack);

        Assert.That(game.Game.Outcome, Is.EqualTo(GameOutcome.Defeat));
        Assert.That(game.Player(1).Health, Is.Zero);
        Assert.That(game.Player(2).Health, Is.EqualTo(Full), "Later attacks are dropped.");
    }

    [Test]
    public void ACardCanDefeatItsOwnPlayer()
    {
        using var game = new GameFixture(trackHeroes: true, cards: new[] { Card(Heal(-Full, TargetMode.ActivePlayer), Attack(1)) });
        game.StartActionPhase();
        game.Play(0);

        Assert.That(game.Game.Outcome, Is.EqualTo(GameOutcome.Defeat));
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(50));
    }

    [Test]
    public void HealingAffectsTheChosenPlayerUpToTheStartingHealth()
    {
        using var game = new GameFixture(trackHeroes: true, cards: new[]
        {
            Card(Heal(5, TargetMode.OnePlayer), new DrawCardEffect { cardsToDraw = Value(2), targetMode = TargetMode.PreviousTarget })
        });
        foreach (Player player in game.Game.Players)
            player.SetHealth(Full - 3);
        game.StartActionPhase();
        game.Play(0);
        game.ChoosePlayer(2);

        Assert.That(game.Player(2).Health, Is.EqualTo(Full));
        Assert.That(game.Player(1).Health, Is.EqualTo(Full - 3));
        Assert.That(game.LastMessage, Does.StartWith("Spieler 2: 2 Karten"));
    }

    [Test]
    public void TwoPlayersMustBeDifferent()
    {
        using var game = new GameFixture(trackHeroes: true, cards: new[] { Card(Heal(-1, TargetMode.TwoPlayers)) });
        game.StartActionPhase();
        game.Play(0);
        game.ChoosePlayer(2);
        game.ClickPlayer(2);
        Assert.That(game.Game.Dialogs.IsSelectingPlayer, Is.True);
        game.ChoosePlayer(3);

        Assert.That(game.Game.Players.Select(player => player.Health), Is.EqualTo(new[] { Full, Full - 1, Full - 1 }));
    }

    [Test]
    public void StatusTokensCanBeRemovedFromAllPlayers()
    {
        using var game = new GameFixture(trackHeroes: true, cards: new[]
        {
            Card(new RemoveStatusCardEffect { tokensToRemove = Value(2), targetMode = TargetMode.AllPlayers })
        });
        game.Player(1).SetTokens(StatusEffectType.Poison, 3);
        game.Player(2).SetTokens(StatusEffectType.Poison, 1);
        game.StartActionPhase();
        game.Play(0);

        Assert.That(game.Game.Players.Select(player => player.GetTokens(StatusEffectType.Poison)), Is.EqualTo(new[] { 1, 0, 0 }));
    }

    [Test]
    public void BossAbilitiesHurtTheHeroesAndSayHowMuch()
    {
        var trigger = new BossHitReactionTrigger { hitThreshold = 1, popupText = "Revenge!" };
        trigger.effects.Add(new BossDamagePlayersEffect { damage = new BossEffectValue { constant = 3 }, targetMode = BossTargetMode.ActivePlayer });
        trigger.effects.Add(new BossStatusPlayersEffect { statusEffect = StatusEffectType.Poison, tokens = new BossEffectValue { constant = 2 } });
        using var game = new GameFixture(trackHeroes: true, triggers: new BossTrigger[] { trigger }, cards: new[] { Card(Attack(1)) });
        game.StartActionPhase(2);
        game.Play(0);

        Assert.That(game.LastMessage, Does.StartWith("Revenge!").And.Contain("3 Schaden für Spieler 2"));
        Assert.That(game.Game.Players.Select(player => player.Health), Is.EqualTo(new[] { Full, Full - 3, Full }));
        Assert.That(game.Game.Players.Select(player => player.GetTokens(StatusEffectType.Poison)), Is.All.EqualTo(2));
    }

    [Test]
    public void TheModeCanChangeDuringAFight()
    {
        using var game = new GameFixture(playerCount: 1, cards: new[] { Card(Heal(-2, TargetMode.ActivePlayer)) });
        game.StartActionPhase();
        game.Play(0);
        game.Game.Heroes.SetAutomatic(true);
        game.Play(0);
        Assert.That(game.Player(1).Health, Is.EqualTo(Full - 2));
        game.Game.Heroes.SetAutomatic(false);
        game.Play(0);
        Assert.That(game.Player(1).Health, Is.EqualTo(Full - 2));
    }

    [Test]
    public void ChangingTheStartingHealthKeepsTheDamageTaken()
    {
        var player = new Player(1);
        player.ResetVitals();
        player.SetHealth(Full - 4);
        player.SetMaxHealth(30);
        Assert.That(player.Health, Is.EqualTo(26));
        player.SetMaxHealth(2);
        Assert.That(player.Health, Is.EqualTo(1));
    }

    [Test]
    public void SettingsAreRemembered()
    {
        const string prefix = "Test.Settings.";
        try
        {
            var settings = new GameSettings(prefix);
            int changes = 0;
            settings.OnChanged += () => changes++;
            Assert.That(settings.TrackHeroes, Is.False, "Counters are the default, as in the rulebook.");
            Assert.That(settings.ShowCameraPicture, Is.True);
            Assert.That(settings.OnlyNecessaryMessages, Is.False);
            settings.ShowCameraPicture = false;
            settings.OnlyNecessaryMessages = true;
            settings.TrackHeroes = true;
            settings.SetStartHealth(2, 31);
            settings.SetStartHealth(3, -5);

            var reloaded = new GameSettings(prefix);
            Assert.That(changes, Is.EqualTo(5));
            Assert.That(reloaded.ShowCameraPicture, Is.False);
            Assert.That(reloaded.OnlyNecessaryMessages, Is.True);
            Assert.That(reloaded.TrackHeroes, Is.True);
            Assert.That(reloaded.GetStartHealth(1), Is.EqualTo(Full));
            Assert.That(reloaded.GetStartHealth(2), Is.EqualTo(31));
            Assert.That(reloaded.GetStartHealth(3), Is.EqualTo(1));
        }
        finally
        {
            foreach (string key in new[] { "TrackHeroes", "ShowCameraPicture", "OnlyNecessaryMessages", "StartHealth.2", "StartHealth.3" })
                UnityEngine.PlayerPrefs.DeleteKey(prefix + key);
        }
    }
}
