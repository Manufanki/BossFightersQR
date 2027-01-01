using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// The building blocks for boss abilities: forms, parts, marks, variables, conditions and the
// effects that use them.
public class BossBuildingBlockTests
{
    private static BossEffectValue Value(int amount) => new BossEffectValue { constant = amount };

    private static T With<T>(T trigger, params BossEffect[] effects) where T : BossTrigger
    {
        trigger.effects.AddRange(effects);
        return trigger;
    }

    private static T If<T>(T trigger, params BossCondition[] conditions) where T : BossTrigger
    {
        trigger.conditions.AddRange(conditions);
        return trigger;
    }

    private static CardEffect[] Attack(DamageType type, int amount) =>
        new CardEffect[] { new AttackCardEffect { damageType = type, damage = new EffectValue { constant = amount } } };

    private static CardEffect[] Support(DamageType type, int amount) =>
        new CardEffect[] { new SupportCardEffect { damageType = type, damage = new EffectValue { constant = amount } } };

    private static readonly CardEffect[] Heal = { new HealCardEffect { targetMode = TargetMode.ActivePlayer, healing = new EffectValue { constant = 1 } } };

    private static BossTrigger Hit(params BossEffect[] effects) => With(new BossHitReactionTrigger { hitThreshold = 1 }, effects);

    private static GameFixture Fight(BossTrigger[] triggers, CardEffect[][] cards, System.Action<BossData> configure = null,
        int hp = 50, int shield = 0, bool track = true, int players = 3) =>
        new GameFixture(playerCount: players, bossHP: hp, shield: shield, triggers: triggers, cards: cards, trackHeroes: track, configure: configure);

    // Forms

    [Test]
    public void AFormHasItsOwnShieldsAndIgnoresAttacks()
    {
        using var game = Fight(null, new[] { Attack(DamageType.Melee, 5), Attack(DamageType.Magic, 5) }, boss =>
        {
            boss.forms.Add(new BossFormData { name = "Luft", shields = new BossShieldSet { magic = 2 }, immuneTo = { DamageType.Melee } });
            boss.startForm = "Luft";
        }, shield: 9);
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(50));
        Assert.That(game.LastMessage, Does.Contain("erreichen den Boss gerade nicht"));
        game.Play(1);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(47));
    }

    [Test]
    public void ABossMayReturnOnceWithNewHealth()
    {
        BossTrigger revive = With(new BossDefeatedTrigger(), new BossEnterFormEffect { form = "Zweites Leben" });
        using var game = Fight(new[] { revive }, new[] { Attack(DamageType.True, 100) },
            boss => boss.forms.Add(new BossFormData { name = "Zweites Leben", maxHP = 30 }));
        game.StartActionPhase();
        game.Play(0);
        Assert.That((game.Boss.CurrentHP, game.Boss.MaxHP, game.Game.Outcome), Is.EqualTo((30, 30, GameOutcome.None)));
        game.Scan(0);
        game.DismissMessages();
        Assert.That(game.Game.Outcome, Is.EqualTo(GameOutcome.Victory));
    }

    // Parts

    [Test]
    public void SharedDamageHitsPartAndBoss()
    {
        using var game = Fight(new BossTrigger[] { With(new BossPartTrigger { part = "Kopf" }, new BossPoisonEffect { tokens = Value(3) }) },
            new[] { Attack(DamageType.Melee, 6), Attack(DamageType.Magic, 6) },
            boss => boss.parts.Add(new BossPartData { name = "Kopf", health = 10, weakness = DamageType.Melee }));
        game.StartActionPhase();
        game.Play(1);
        Assert.That((game.Boss.CurrentHP, game.Boss.GetPart("Kopf").Health), Is.EqualTo((44, 10)));
        game.Play(0);
        Assert.That((game.Boss.CurrentHP, game.Boss.GetPart("Kopf").Health), Is.EqualTo((38, 4)));
        Assert.That(game.Boss.PoisonTokens, Is.Zero);
        game.Play(0);
        Assert.That((game.Boss.CurrentHP, game.Boss.GetPart("Kopf").IsDefeated, game.Boss.PoisonTokens), Is.EqualTo((32, true, 3)));
    }

    [Test]
    public void ABlockingPartSwallowsTheOverflow()
    {
        using var game = Fight(null, new[] { Attack(DamageType.Melee, 20) },
            boss => boss.parts.Add(new BossPartData { name = "Diener", health = 5, rule = BossPartRule.Blocks, weakness = DamageType.Melee }));
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(50));
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(30));
    }

    [Test]
    public void AGuardOnlyFearsItsWeakness()
    {
        using var game = Fight(new[] { With(new BossPartTrigger { moment = BossPartMoment.Hit }, new BossChangeGuardEffect()) },
            new[] { Attack(DamageType.Melee, 6), Support(DamageType.Melee, 6) }, boss =>
            {
                boss.parts.Add(new BossPartData { name = "A", health = 9, rule = BossPartRule.Guards, weakness = DamageType.Melee, source = BossPartSource.Attack, damageToBoss = 1 });
                boss.parts.Add(new BossPartData { name = "B", health = 9, rule = BossPartRule.Guards, weakness = DamageType.Melee, source = BossPartSource.Support, damageToBoss = 1 });
            });
        game.StartActionPhase();
        Assert.That(game.Boss.Guard.Name, Is.EqualTo("A"));
        game.Play(0);
        Assert.That((game.Boss.GetPart("A").Health, game.Boss.CurrentHP, game.Boss.Guard.Name), Is.EqualTo((3, 49, "B")));
        game.Play(0);
        Assert.That((game.Boss.GetPart("B").Health, game.Boss.Guard.Name), Is.EqualTo((8, "A")));
        game.Play(1);
        Assert.That((game.Boss.GetPart("A").Health, game.Boss.Guard.Name), Is.EqualTo((2, "B")));
    }

    [Test]
    public void PartsComeBack()
    {
        using var game = Fight(new[] { Hit(new BossPartEffect { change = BossPartChange.Restore }) }, new[] { Attack(DamageType.True, 1) },
            boss => boss.parts.Add(new BossPartData { name = "Klecks", health = 4, startsDefeated = true, rule = BossPartRule.Blocks }));
        game.StartActionPhase();
        Assert.That(game.Boss.PresentParts, Is.Empty);
        game.Play(0);
        Assert.That(game.Boss.PresentParts.Single().Health, Is.EqualTo(4));
    }

    // Shields

    [Test]
    public void AMarkedShieldSetsOffItsAbilityOnce()
    {
        using var game = Fight(new[] { With(new BossMarkedShieldTrigger { mark = ShieldMark.Spikes }, new BossDamagePlayersEffect { targetMode = BossTargetMode.ActivePlayer, damage = Value(5) }) },
            new[] { Attack(DamageType.Melee, 9) },
            boss => boss.shieldRules = new BossShieldRules { markedShields = 3, marks = { ShieldMark.Spikes } }, shield: 3);
        game.StartActionPhase();
        Assert.That(game.Boss.GetShieldMark(ShieldType.Melee), Is.EqualTo(ShieldMark.Spikes));
        game.Play(0);
        Assert.That((game.Player(1).Health, game.Boss.GetShieldMark(ShieldType.Melee)), Is.EqualTo((19, ShieldMark.None)));
        game.Play(0);
        Assert.That(game.Player(2).Health, Is.EqualTo(24));
    }

    [Test]
    public void ARemovedShieldLosesItsMark()
    {
        using var game = Fight(new BossTrigger[] { With(new BossRoundTrigger { phase = GamePhase.Planning }, new BossShieldChangeEffect { change = BossShieldChange.SetTo, amount = Value(0) }) },
            null, boss => boss.shieldRules = new BossShieldRules { markedShields = 3, marks = { ShieldMark.Poison } }, shield: 3);
        game.AdvanceTo(GamePhase.Shield);
        Assert.That(ShieldSet.AllTypes.Select(game.Boss.GetShieldMark), Is.All.EqualTo(ShieldMark.None));
    }

    [Test]
    public void ShieldsGrowEachRound()
    {
        using var game = Fight(null, new[] { Attack(DamageType.True, 1) }, boss => boss.shieldRules.growthPerRound = 2, shield: 3);
        game.StartActionPhase();
        Assert.That(game.Boss.GetShield(ShieldType.Magic), Is.EqualTo(3));
        game.FinishActionPhase(0);
        game.AdvanceTo(GamePhase.Shield, 2);
        Assert.That(game.Boss.GetShield(ShieldType.Magic), Is.EqualTo(5));
    }

    // Variables, marks on heroes and conditions

    [Test]
    public void AVariableSetsOffAnAbilityInBothDirections()
    {
        BossTrigger[] triggers =
        {
            With(new BossCardPlayedTrigger { kind = BossCardKind.Healing }, new BossVariableEffect { variable = "Ladung", amount = Value(2) }),
            With(new BossCardPlayedTrigger { kind = BossCardKind.Attack }, new BossVariableEffect { variable = "Ladung", change = BossVariableChange.Subtract, amount = Value(4) }),
            With(new BossVariableTrigger { variable = "Ladung", reaches = 4 }, new BossPoisonEffect { tokens = Value(1) }),
            With(new BossVariableTrigger { variable = "Ladung", direction = BossVariableDirection.Falls, reaches = 0 }, new BossPoisonEffect { tokens = Value(10) })
        };
        using var game = Fight(triggers, new[] { Heal, Attack(DamageType.Melee, 1) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That((game.Boss.GetVariable("Ladung"), game.Boss.PoisonTokens), Is.EqualTo((2m, 0)));
        game.Play(0);
        Assert.That((game.Boss.GetVariable("Ladung"), game.Boss.PoisonTokens), Is.EqualTo((4m, 1)));
        game.Play(1);
        Assert.That((game.Boss.GetVariable("Ladung"), game.Boss.PoisonTokens), Is.EqualTo((0m, 11)));
    }

    [Test]
    public void AnAbilityUsesWhatItHasJustCounted()
    {
        BossTrigger hit = Hit(new BossVariableEffect { variable = "Zorn", amount = Value(2) },
            new BossDamagePlayersEffect { targetMode = BossTargetMode.ActivePlayer, damage = new BossEffectValue { mode = BossEffectValue.Mode.Variable, name = "Zorn" } });
        using var game = Fight(new[] { hit }, new[] { Attack(DamageType.True, 1) });
        game.StartActionPhase();
        int before = game.Player(2).Health;
        game.Play(0);
        Assert.That(game.Player(1).Health, Is.EqualTo(before - 2));
        // The next hero has their turn.
        game.Play(0);
        Assert.That(game.Player(2).Health, Is.EqualTo(before - 4));
    }

    [Test]
    public void VariablesKeepTheirTypeAndTheirLimits()
    {
        using var game = Fight(null, null, boss =>
        {
            boss.variables.Add(new BossVariableData { name = "Zorn", start = 2, hasLimits = true, min = 0, max = 5 });
            boss.variables.Add(new BossVariableData { name = "Hitze", type = BossVariableType.Decimal, start = 1.5f });
            boss.variables.Add(new BossVariableData { name = "Wach", type = BossVariableType.YesNo, start = 1 });
        });
        BossController fighter = game.Boss;
        Assert.That((fighter.GetVariable("Zorn"), fighter.GetVariable("Hitze"), fighter.GetVariable("Wach")), Is.EqualTo((2m, 1.5m, 1m)));
        fighter.SetVariable("Zorn", 9);
        fighter.SetVariable("Hitze", 10m / 3);
        fighter.SetVariable("Wach", 7);
        Assert.That((fighter.GetVariable("Zorn"), fighter.GetVariable("Hitze"), fighter.GetVariable("Wach")), Is.EqualTo((5m, 3.33m, 1m)));
        fighter.SetVariable("Zorn", -4);
        Assert.That(fighter.GetVariable("Zorn"), Is.Zero);
    }

    [TestCase(BossVariableChange.Add, 7.5)]
    [TestCase(BossVariableChange.Subtract, 2.5)]
    [TestCase(BossVariableChange.Multiply, 12.5)]
    [TestCase(BossVariableChange.Divide, 2)]
    [TestCase(BossVariableChange.SetTo, 2.5)]
    [TestCase(BossVariableChange.Toggle, 0)]
    public void VariablesCanBeCalculatedWith(BossVariableChange change, double expected)
    {
        BossTrigger hit = Hit(new BossVariableEffect { variable = "Hitze", change = change, amount = new BossEffectValue { constant = 2.5f } });
        using var game = Fight(new[] { hit }, new[] { Attack(DamageType.True, 1) },
            boss => boss.variables.Add(new BossVariableData { name = "Hitze", type = BossVariableType.Decimal, start = 5 }));
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Boss.GetVariable("Hitze"), Is.EqualTo((decimal)expected));
    }

    [TestCase(BossComparison.Equal, 3, true)]
    [TestCase(BossComparison.NotEqual, 3, false)]
    [TestCase(BossComparison.Greater, 3, false)]
    [TestCase(BossComparison.Greater, 2, true)]
    [TestCase(BossComparison.AtLeast, 3, true)]
    [TestCase(BossComparison.Less, 3, false)]
    [TestCase(BossComparison.AtMost, 3, true)]
    [TestCase(BossComparison.Between, 1, true)]
    [TestCase(BossComparison.Between, 5, false)]
    public void VariablesCanBeCompared(BossComparison comparison, int other, bool expected)
    {
        using var game = Fight(null, null, boss => boss.variables.Add(new BossVariableData { name = "Zorn", start = 3 }));
        var condition = new BossCompareCondition { comparison = comparison, other = Value(other), upTo = Value(4) };
        condition.value.name = "Zorn";
        Assert.That(condition.IsMet(new BossWidgetState(game.Game)), Is.EqualTo(expected));
    }

    [TestCase(BossRounding.Down, 2)]
    [TestCase(BossRounding.Up, 3)]
    [TestCase(BossRounding.Nearest, 3)]
    public void AValueCalculatesWithTwoNumbersAndIsRounded(BossRounding rounding, int expected)
    {
        using var game = Fight(null, null, boss => boss.variables.Add(new BossVariableData { name = "Zorn", start = 5 }));
        var half = new BossEffectValue
        {
            mode = BossEffectValue.Mode.Variable, name = "Zorn", operation = BossOperation.DividedBy,
            second = new BossValueSource { constant = 2 }, rounding = rounding
        };
        Assert.That(half.Evaluate(new BossWidgetState(game.Game)), Is.EqualTo(expected));
    }

    [Test]
    public void AVariableMayStartAgainEveryRound()
    {
        using var game = Fight(null, null, boss => boss.variables.Add(new BossVariableData { name = "Zorn", start = 1, reset = BossVariableReset.EveryRound }));
        game.Boss.SetVariable("Zorn", 4);
        game.Boss.ResetShields(2);
        Assert.That(game.Boss.GetVariable("Zorn"), Is.EqualTo(1m));
    }

    [Test]
    public void AMarkMovesToAnotherHeroAndIsATarget()
    {
        BossTrigger[] triggers =
        {
            If(Hit(new BossMarkHeroEffect { mark = "Bombe", targetMode = BossTargetMode.ActivePlayer }), new BossActiveHeroMarkedCondition { isNot = true }),
            With(new BossCardPlayedTrigger { kind = BossCardKind.Healing },
                new BossDamagePlayersEffect { targetMode = BossTargetMode.MarkedPlayer, damage = Value(9) },
                new BossDamagePlayersEffect { targetMode = BossTargetMode.UnmarkedPlayers, damage = Value(2) })
        };
        using var game = Fight(triggers, new[] { Attack(DamageType.True, 1), Heal });
        game.StartActionPhase();
        game.Play(0);
        Assert.That((game.Boss.MarkedHero, game.Boss.HeroMark), Is.EqualTo((game.Player(1), "Bombe")));
        game.Play(1);
        Assert.That(game.Game.Players.Select(player => player.Health), Is.EqualTo(new[] { 15, 22, 22 }));
    }

    [Test]
    public void AllConditionsMustBeMet()
    {
        BossTrigger ability = If(Hit(new BossPoisonEffect { tokens = Value(1) }),
            new BossHealthCondition { toPercent = 50 }, new BossShieldCondition { atLeast = 0, atMost = 0 }, new BossRoundCondition { cycle = 3, position = 1 });
        using var game = Fight(new[] { ability }, new[] { Attack(DamageType.True, 20) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Boss.PoisonTokens, Is.Zero);
        game.Play(0);
        Assert.That(game.Boss.PoisonTokens, Is.EqualTo(1));
    }

    [TestCase(1, 3, 1, true)]
    [TestCase(4, 3, 1, true)]
    [TestCase(5, 3, 1, false)]
    [TestCase(5, 3, 2, true)]
    public void RoundsCanFormACycle(int round, int cycle, int position, bool expected) =>
        Assert.That(new BossRoundCondition { cycle = cycle, position = position }.IsMet(new State { Round = round }), Is.EqualTo(expected));

    private class State : IBossState
    {
        public BossController Boss => null;
        public HeroTracker Heroes => null;
        public Player ActiveHero => null;
        public int Round { get; set; }
        public IRandom Random => null;
        public decimal GetVariable(string variable) => 0;
    }

    [TestCase(TriggerLimit.None, 4)]
    [TestCase(TriggerLimit.OncePerHeroAndRound, 3)]
    [TestCase(TriggerLimit.OncePerRound, 1)]
    public void AbilitiesCanBeLimited(TriggerLimit limit, int expected)
    {
        BossTrigger ability = Hit(new BossPoisonEffect { tokens = Value(1) });
        ability.limit = limit;
        using var game = Fight(new[] { ability }, new[] { Attack(DamageType.True, 1) });
        game.StartActionPhase();
        for (int i = 0; i < 4; i++)
            game.Play(0);
        Assert.That(game.Boss.PoisonTokens, Is.EqualTo(expected));
    }

    // Reactions and effects

    [Test]
    public void TheBossReactsToTheNumberOfAttacks()
    {
        using var game = Fight(new[] { With(new BossCardPlayedTrigger { fromCount = 2, toCount = 2 }, new BossWeakenHeroesEffect { targetMode = BossTargetMode.ActivePlayer, amount = Value(3) }) },
            new[] { Attack(DamageType.Melee, 5) }, players: 1);
        game.StartActionPhase();
        game.Play(0);
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(40));
        game.Play(0);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(38));
    }

    [Test]
    public void TheHeroWithTheMostHealthIsHit()
    {
        using var game = Fight(new[] { Hit(new BossDamagePlayersEffect { targetMode = BossTargetMode.MostHealth, damage = Value(4) }) }, new[] { Attack(DamageType.True, 1) });
        game.Player(1).SetHealth(10);
        game.Player(3).SetHealth(11);
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Game.Players.Select(player => player.Health), Is.EqualTo(new[] { 10, 20, 11 }));
    }

    [Test]
    public void HeroesDecideHowOftenTheyPay()
    {
        var choice = new BossChoiceEffect
        {
            targetMode = BossTargetMode.ActivePlayer, times = Value(5),
            options =
            {
                new BossChoiceOption { text = "Karte", effects = { new BossCardsEffect { targetMode = BossTargetMode.ActivePlayer, action = BossCardAction.DiscardFromHand, cards = Value(1) } } },
                new BossChoiceOption { text = "Leben", effects = { new BossDamagePlayersEffect { targetMode = BossTargetMode.ActivePlayer, damage = Value(2) } } }
            }
        };
        using var game = Fight(new[] { Hit(choice) }, new[] { Attack(DamageType.True, 1) });
        game.StartActionPhase();
        game.Play(0);
        game.Choose("2");
        Assert.That(game.Player(1).Health, Is.EqualTo(24 - 6));
    }

    [Test]
    public void TheBossMayStrikeDuringTheActionPhase()
    {
        using var game = Fight(new[] { Hit(new BossAttackNowEffect()) }, new[] { Attack(DamageType.True, 1) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Game.Players.Select(player => player.Health), Is.All.EqualTo(19));
        Assert.That(game.Boss.PlannedAttacks, Is.Empty);
        Assert.That(game.Game.CurrentPhase, Is.EqualTo(GamePhase.Action));
    }

    [Test]
    public void TheBossThreatensOnlyWhoProvokesIt()
    {
        using var game = Fight(new[] { Hit(new BossThreatenEffect { targetMode = BossTargetMode.ActivePlayer, increase = Value(2) }) }, new[] { Attack(DamageType.True, 1) },
            boss => boss.attackSelection = BossAttackSelection.OnlyByAbilities, players: 2);
        game.StartActionPhase();
        Assert.That(game.Boss.PlannedAttacks, Is.Empty);
        game.Play(0);
        Assert.That(game.Boss.GetPlannedAttack(game.Player(1)).Damage, Is.EqualTo(5));
        game.Play(0);
        Assert.That(game.Boss.PlannedAttacks.Count, Is.EqualTo(2));
        game.Play(0);
        Assert.That(game.Boss.GetPlannedAttack(game.Player(1)).Damage, Is.EqualTo(7));
    }

    [Test]
    public void EveryHurtHeroHealsTheBoss()
    {
        using var game = Fight(new[] { With(new BossHeroHurtTrigger(), new BossHealEffect { amount = Value(3) }) },
            new[] { Attack(DamageType.True, 2) });
        game.StartActionPhase();
        game.FinishActionPhase(0);
        int before = game.Boss.CurrentHP;
        game.AdvanceTo(GamePhase.Status);
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(before + 9));
    }

    [Test]
    public void ARandomEffectShowsWhatWasDrawn()
    {
        BossRandomOutcome Poison(int tokens) => new BossRandomOutcome { effects = { new BossPoisonEffect { tokens = Value(tokens) } } };
        using var game = Fight(new[] { Hit(new BossRandomEffect { outcomes = { Poison(1), Poison(2) } }) }, new[] { Attack(DamageType.True, 1) });
        game.StartActionPhase();
        game.Play(0);
        Assert.That(game.Messages.Any(message => message.Contains($"Der Boss erhält {game.Boss.PoisonTokens} Giftmarker")), Is.True);
    }

    [Test]
    public void ASilentAbilityShowsNothing()
    {
        BossTrigger ability = Hit(new BossSecretEffect { secret = BossSecret.Health });
        ability.silent = true;
        using var game = Fight(new[] { ability }, new[] { Attack(DamageType.True, 1) });
        game.StartActionPhase();
        int before = game.Messages.Count;
        game.Play(0);
        Assert.That(game.Messages.Count, Is.EqualTo(before + 1), "Only the card itself.");
        Assert.That(game.Boss.Hides(BossSecret.Health), Is.True);
        Assert.That(game.Boss.Hides(BossSecret.AttackEffects), Is.False);
    }

    // Numbers

    [Test]
    public void AnEnragedBossHitsHarderEveryRound()
    {
        using var game = Fight(null, new[] { Attack(DamageType.True, 1) }, boss => boss.enrageRound = 2, track: false);
        int[] damage = Enumerable.Range(1, 3).Select(round =>
        {
            game.StartActionPhase(1, round);
            int planned = game.Boss.GetPlannedAttack(game.Player(1)).Damage;
            game.FinishActionPhase(0);
            return planned;
        }).ToArray();
        Assert.That(damage, Is.EqualTo(new[] { 5, 7, 9 }));
    }

    [TestCase(1, 25)]
    [TestCase(2, 50)]
    [TestCase(3, 75)]
    public void HealthFollowsTheSizeOfTheGroup(int heroes, int expected)
    {
        using var game = Fight(null, null, boss => boss.healthForHeroes = 2, players: heroes);
        Assert.That(game.Boss.MaxHP, Is.EqualTo(expected));
    }

    [Test]
    public void MistakesInTheDataAreFound()
    {
        var boss = UnityEngine.ScriptableObject.CreateInstance<BossData>();
        boss.modularTriggers.Add(With(new BossPartTrigger { triggerName = "Hieb", part = "Arm" }, new BossEnterFormEffect { form = "Geist" }));
        List<string> problems = boss.FindProblems();
        Assert.That(problems, Has.Count.EqualTo(2));
        Assert.That(problems, Has.Some.Contain("Arm").And.Some.Contain("Geist"));
        UnityEngine.Object.DestroyImmediate(boss);
    }
}
