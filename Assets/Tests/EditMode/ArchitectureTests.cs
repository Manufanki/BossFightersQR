using System.Linq;
using NUnit.Framework;

// The rules must stay usable without a scene or UI (tests, simulations, a later web port).
public class ArchitectureTests
{
    [Test]
    public void CoreDoesNotDependOnUIOrSceneCode()
    {
        string[] references = typeof(GameSession).Assembly.GetReferencedAssemblies().Select(name => name.Name).ToArray();

        Assert.That(references, Has.None.Contains("UIElements"));
        Assert.That(references, Has.None.EqualTo("BossFighters.Game"));
        Assert.That(references, Has.None.StartsWith("UnityEditor"));
        Assert.That(references, Has.None.StartsWith("zxing").IgnoreCase);
    }

    [Test]
    public void TheSameSeedProducesTheSameFight()
    {
        int[] Plan()
        {
            using var game = new GameFixture(playerCount: 4, random: new SystemRandom(7), triggers: new BossTrigger[]
            {
                new BossRoundTrigger
                {
                    phase = GamePhase.Planning,
                    effects = { new BossAttackUpEffect { amount = new BossEffectValue { mode = BossEffectValue.Mode.RandomRange, min = 1, max = 1000 } } }
                }
            });
            game.AdvanceTo(GamePhase.Shield);
            return game.Boss.PlannedAttacks.Select(attack => attack.Damage).ToArray();
        }

        Assert.That(Plan(), Is.EqualTo(Plan()));
    }
}
