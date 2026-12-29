using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

// Plays every real card from the project once and checks that the game never gets stuck.
public class AllCardsPlayTests
{
    private static IEnumerable<string> CardPaths() =>
        AssetDatabase.FindAssets("t:CardData").Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path);

    [Test]
    public void CardResolvesAndCostsOneAction([ValueSource(nameof(CardPaths))] string path, [Values] bool trackHeroes)
    {
        CardData card = AssetDatabase.LoadAssetAtPath<CardData>(path);
        CardEffect[] filler = { new HealCardEffect { targetMode = TargetMode.ActivePlayer } };
        using var game = new GameFixture(playerCount: 3, bossHP: 500, shield: 3,
            cards: new[] { card.effects.ToArray(), filler }, trackHeroes: trackHeroes);
        game.StartActionPhase(1);
        int lightning = card.effects.Sum(effect => effect is LightningCardEffect l ? l.additionalActions
            : effect is ExtraTurnCardEffect { targetMode: TargetMode.ActivePlayer } ? 1 : 0);

        // Two different heroes have to be chosen.
        bool hasTwoTargets = card.effects.Any(effect => effect is HealCardEffect { targetMode: TargetMode.TwoPlayers });

        game.Play(0);
        // Answer every selection; extra turns are played with a neutral card.
        bool playsFromPile = card.effects.Any(effect => effect is PlayFromPileCardEffect { targetMode: TargetMode.ActivePlayer });
        if (playsFromPile)
        {
            Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(1)));
            game.Play(1);
        }
        for (int i = 0; i < 20 && (game.Game.Dialogs.IsChoosing || game.Game.Dialogs.IsSelectingPlayer || game.Game.Dialogs.IsSelectingShield || game.Game.CurrentPlayer == game.Player(3)); i++)
        {
            if (game.Game.Dialogs.IsChoosing)
                game.Choose(game.Game.Dialogs.ActiveOptions[0]);
            else if (game.Game.Dialogs.IsSelectingPlayer)
                game.ChoosePlayer(hasTwoTargets && i % 2 == 1 ? 2 : 3);
            else if (game.Game.Dialogs.IsSelectingShield)
                game.ChooseShield(ShieldType.Melee);
            else
                game.Play(1);
        }

        Assert.That(game.Game.HasPendingSteps, Is.False);
        Assert.That(game.Player(1).ActionsRemaining, Is.EqualTo(2 + lightning));
        Assert.That(game.Player(3).ActionsRemaining, Is.EqualTo(3));
        Assert.That(game.Game.CurrentPlayer, Is.SameAs(game.Player(lightning > 0 ? 1 : 2)));
    }
}
