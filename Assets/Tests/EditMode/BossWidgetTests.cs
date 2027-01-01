using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// The displays of a boss read the fight correctly and never change it, and the rules of the
// stone giant, whose charge is shown by one of them.
public class BossWidgetTests
{
    private static readonly CardEffect[] Lightning = { new LightningCardEffect() };
    private static readonly CardEffect[] Heal = { new HealCardEffect { targetMode = TargetMode.ActivePlayer, healing = new EffectValue { constant = 1 } } };
    private static readonly CardEffect[] Poison = { new AttackCardEffect { damageType = DamageType.Poison, damage = new EffectValue { constant = 3 } } };
    private static readonly CardEffect[] BigHit = { new AttackCardEffect { damageType = DamageType.Melee, damage = new EffectValue { constant = 30 } } };

    private static BossData LoadBoss(int rank) => AssetDatabase.FindAssets("t:BossData", new[] { "Assets/Resources/Bosses" })
        .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<BossData>).Single(boss => boss.rank == rank && boss.name != "NewBoss" && boss.name.StartsWith($"{rank:00} "));

    // A fight with the data of a real boss.
    private static GameFixture Fight(int rank, params CardEffect[][] cards)
    {
        BossData source = LoadBoss(rank);
        return new GameFixture(playerCount: 2, cards: cards, trackHeroes: true, configure: boss => EditorUtility.CopySerialized(source, boss));
    }

    private static BossEffectValue Variable(string name) => new BossEffectValue { mode = BossEffectValue.Mode.Variable, name = name };

    [Test]
    public void LightningChargesTheStonelingAndHurtsMoreEachTime()
    {
        using var game = Fight(4, Lightning, Heal);
        var steps = (BossStepsWidget)game.Boss.Data.widgets.Single();
        var state = new BossWidgetState(game.Game);
        game.StartActionPhase();
        Assert.That((steps.GetValue(state), steps.GetHint(state)), Is.EqualTo((0, "Nächster Blitz: 1 Schaden")));

        int health = game.Player(1).Health;
        game.Play(0);
        Assert.That((steps.GetValue(state), game.Player(1).Health), Is.EqualTo((1, health - 1)));
        game.Play(0);
        Assert.That((steps.GetValue(state), game.Player(1).Health), Is.EqualTo((2, health - 3)));
        Assert.That(steps.GetHint(state), Is.EqualTo("Nächster Blitz: 3 Schaden"));

        game.Play(1);
        Assert.That(steps.GetValue(state), Is.EqualTo(2), "Healing does not charge it.");
    }

    [Test]
    public void AStoneShieldHurtsAndTheOthersHealTheGiant()
    {
        using var game = Fight(4, BigHit);
        game.StartActionPhase();
        Assert.That(ShieldSet.AllTypes.Select(game.Boss.GetShieldMark), Is.All.EqualTo(ShieldMark.Spikes));
        int health = game.Player(1).Health;
        game.Play(0);
        Assert.That(game.Player(1).Health, Is.EqualTo(health - 5));

        var shields = new BossEffectValue { mode = BossEffectValue.Mode.MarkedShields, mark = ShieldMark.Spikes };
        Assert.That(shields.Evaluate(new BossWidgetState(game.Game)), Is.EqualTo(2));
        shields.mark = ShieldMark.Poison;
        Assert.That(shields.Evaluate(new BossWidgetState(game.Game)), Is.Zero);
    }

    [Test]
    public void TheGiantTurnsParalysisIntoDamageAndRecoversFromPoison()
    {
        using var game = Fight(4, Poison, Heal);
        foreach (Player player in game.Game.Players)
            player.SetMaxHealth(200);
        for (int round = 1; round <= 2; round++)
        {
            game.StartActionPhase(round: round);
            if (round == 1)
                game.Play(0);
            game.FinishActionPhase(1);
            int before = game.Boss.PoisonTokens;
            if (round == 2)
            {
                game.AdvanceTo(GamePhase.Status, round);
                game.Game.Heroes.AddTokens(game.Player(1), StatusEffectType.Paralysis, 3);
                int tokens = game.Player(1).GetTokens(StatusEffectType.Paralysis), others = game.Player(2).GetTokens(StatusEffectType.Paralysis);
                int first = game.Player(1).Health, second = game.Player(2).Health;
                game.AdvanceTo(GamePhase.DropCards, round);
                Assert.That(first - game.Player(1).Health, Is.EqualTo(2 * tokens));
                Assert.That(second - game.Player(2).Health, Is.EqualTo(2 * others));
            }
            else
                game.AdvanceTo(GamePhase.DropCards, round);
            Assert.That(game.Boss.PoisonTokens, Is.EqualTo(before - 1), $"Round {round}");
        }
    }

    [Test]
    public void TheDragonSwapsItsDisplaysWhenItLands()
    {
        using var game = Fight(3);
        var state = new BossWidgetState(game.Game);
        var bar = game.Boss.Data.widgets.OfType<BossBarWidget>().Single();
        var countdown = game.Boss.Data.widgets.OfType<BossCountdownWidget>().Single();
        BossPart flight = game.Boss.GetPart("Landung");
        Assert.That((bar.IsVisible(state), countdown.IsVisible(state)), Is.EqualTo((true, false)));
        Assert.That((bar.GetValue(state), bar.GetMax(state)), Is.EqualTo((flight.MaxHealth, flight.MaxHealth)));

        game.Boss.SetPartHealth(flight, 0);
        for (int i = 0; i < 20 && game.Boss.FormName != "Am Boden"; i++)
        {
            if (game.Game.Dialogs.HasActivePhasePopup)
                game.Game.DismissPhasePopup();
            game.DismissMessages();
        }
        Assert.That((bar.IsVisible(state), countdown.IsVisible(state)), Is.EqualTo((false, true)));
        Assert.That(countdown.GetValue(state), Is.EqualTo(game.Boss.GetVariable("Startet in")).And.GreaterThan(0));
    }

    [Test]
    public void OnlyTheLeadingHeadOfTheOgreIsActive()
    {
        using var game = Fight(5);
        var heads = game.Boss.Data.widgets.OfType<BossPartsWidget>().Single();
        Assert.That(heads.parts.Select(entry => BossPartsWidget.IsActive(game.Boss, game.Boss.GetPart(entry.part))), Is.EqualTo(new[] { true, false, false }));
        game.Boss.SetPartHealth(game.Boss.GetPart("Kopf Sapper"), 0);
        Assert.That(BossPartsWidget.IsActive(game.Boss, game.Boss.GetPart("Kopf Sapper")), Is.True, "A stunned head still has its turn.");
        game.Boss.EnterForm("Zottel");
        Assert.That(heads.parts.Select(entry => BossPartsWidget.IsActive(game.Boss, game.Boss.GetPart(entry.part))), Is.EqualTo(new[] { false, false, true }));
    }

    // Online every device draws on its own, so a display must not use up random numbers.
    [Test]
    public void DisplaysDoNotTouchTheRandomNumbersOfTheFight()
    {
        var random = new CountingRandom();
        using var game = new GameFixture(random: random);
        int before = random.Calls;
        new BossEffectValue { mode = BossEffectValue.Mode.RandomRange, min = 1, max = 6 }.Evaluate(new BossWidgetState(game.Game));
        new BossChanceCondition().IsMet(new BossWidgetState(game.Game));
        Assert.That(random.Calls, Is.EqualTo(before));
    }

    private sealed class CountingRandom : IRandom
    {
        public int Calls { get; private set; }
        public int Range(int minInclusive, int maxExclusive) { Calls++; return minInclusive; }
    }

    [Test]
    public void MistakesInDisplaysAreReported()
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.variables.Add(new BossVariableData { name = "Zorn" });
        int Count(params BossWidget[] widgets)
        {
            boss.widgets = widgets.ToList();
            return boss.FindProblems().Count;
        }
        BossStepsWidget Steps() => new BossStepsWidget { value = Variable("Zorn") };

        Assert.That(Count(Steps(), Steps()), Is.Zero);
        Assert.That(Count(Steps(), Steps(), Steps()), Is.EqualTo(1), "Too many in one place.");
        Assert.That(Count(new BossStepsWidget()), Is.EqualTo(1), "No variable.");
        Assert.That(Count(new BossBarWidget { value = Variable("Zorn") }), Is.EqualTo(1), "No maximum.");
        Assert.That(Count(new BossCountdownWidget { value = Variable("Zorn"), slot = BossWidgetSlot.BelowName }), Is.EqualTo(1), "Wrong place.");
        Assert.That(Count(new BossPartsWidget { parts = { new BossPartEntry { part = "Kopf" } } }), Is.EqualTo(1), "No such part.");
        BossStepsWidget byChance = Steps();
        byChance.conditions.Add(new BossChanceCondition());
        Assert.That(Count(byChance), Is.EqualTo(1), "Chance.");
        Assert.That(Count((BossWidget)null), Is.EqualTo(1), "Empty.");
        UnityEngine.Object.DestroyImmediate(boss);
    }

    [Test]
    public void EveryKindHasItsOwnNameAndAPlace()
    {
        BossWidget[] kinds = TypeCache.GetTypesDerivedFrom<BossWidget>().Where(type => !type.IsAbstract)
            .Select(type => (BossWidget)Activator.CreateInstance(type)).ToArray();
        Assert.That(kinds.Select(widget => widget.Kind), Is.Unique.And.EquivalentTo(new[] { "bar", "steps", "parts", "countdown" }));
        foreach (BossWidget widget in kinds)
            Assert.That(widget.Slots, Does.Contain(widget.slot), widget.Kind);
    }
}
