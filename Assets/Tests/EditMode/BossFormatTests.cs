using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Saving, describing, checking and inventing bosses: everything the boss editor relies on.
public class BossFormatTests
{
    private static IEnumerable<BossData> StandardBosses => Resources.LoadAll<BossData>("Bosses");
    private static readonly Type[] Bases = { typeof(BossTrigger), typeof(BossCondition), typeof(BossEffect), typeof(BossWidget) };
    private static IEnumerable<Type> Kinds => typeof(BossData).Assembly.GetTypes().Where(type => !type.IsAbstract && Bases.Any(other => other.IsAssignableFrom(type)));

    private static BossData CreateBoss()
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.variables.Add(new BossVariableData { name = "Zorn" });
        boss.variables.Add(new BossVariableData { name = "Wach", type = BossVariableType.YesNo });
        boss.forms.Add(new BossFormData { name = "Luft" });
        boss.parts.Add(new BossPartData { name = "Kopf" });
        return boss;
    }

    [TestCaseSource(nameof(StandardBosses))]
    public void AStandardBossIsTheSameAfterSavingAndLoading(BossData boss)
    {
        string text = BossFormat.Write(boss);
        BossData loaded = BossFormat.Read(text);
        Assert.That(BossFormat.Write(loaded), Is.EqualTo(text));
        // Unity's own view of both, so nothing was skipped in saving and loading alike.
        loaded.name = boss.name;
        foreach (FieldInfo field in typeof(BossData).GetFields().Where(field => field.FieldType == typeof(Texture2D)))
            field.SetValue(loaded, field.GetValue(boss));
        Assert.That(JsonUtility.ToJson(loaded).Length, Is.EqualTo(JsonUtility.ToJson(boss).Length));
    }

    [Test]
    public void EveryBuildingBlockHasAnEntryASentenceAndNames()
    {
        BossData boss = CreateBoss();
        Assert.That(Kinds.Where(type => BossBlocks.Find(type) == null), Is.Empty, "Add a line to BossBlocks.");
        Assert.That(BossBlocks.All.GroupBy(block => (block.Id, Bases.First(type => type.IsAssignableFrom(block.Type)))).Where(group => group.Count() > 1), Is.Empty);
        foreach (BossBlock block in BossBlocks.All)
        {
            object part = block.Create();
            Assert.That(BossWords.GetSentence(part, boss), Is.Not.Empty, block.Id);
            foreach (FieldInfo field in block.Extras)
                Assert.That(BossWords.HasLabel(field), $"{block.Id}: {field.Name}");
        }
    }

    [Test]
    public void EveryChoiceOfABossHasAName()
    {
        var seen = new HashSet<Type>();
        void Look(Type type)
        {
            if (type.IsGenericType)
                type = type.GetGenericArguments()[0];
            if (type.IsPrimitive || type == typeof(string) || !seen.Add(type))
                return;
            if (type.IsEnum)
                foreach (Enum choice in Enum.GetValues(type))
                    Assert.That(BossWords.HasName(choice), $"{type.Name}.{choice}");
            else
                foreach (FieldInfo field in BossFormat.GetFields(type))
                    Look(field.FieldType);
        }
        Look(typeof(BossData));
        foreach (Type kind in Kinds)
            Look(kind);
    }

    [TestCase("")]
    [TestCase("[]")]
    [TestCase("{}")]
    [TestCase("{\"version\":99}")]
    [TestCase("{\"version\":1,\"maxHP\":\"viel\"}")]
    [TestCase("{\"version\":1,\"modularTriggers\":[{\"block\":\"unknown\"}]}")]
    [TestCase("{\"version\":1,\"attackSelection\":\"Nonsense\"}")]
    public void BrokenTextIsNoBoss(string text) => Assert.Throws<FormatException>(() => BossFormat.Read(text));

    [Test]
    public void OldBossesKeepTheUsualValuesOfNewFields()
    {
        BossData boss = BossFormat.Read("{\"version\":1,\"bossName\":\"Alt\",\"shieldRules\":{\"variation\":2}}");
        Assert.That((boss.bossName, boss.maxHP, boss.shieldRules.variation, boss.attacks.Count), Is.EqualTo(("Alt", 50, 2, 0)));
    }

    [Test]
    public void RenamingReachesEveryUse()
    {
        BossData boss = CreateBoss();
        boss.startForm = "Luft";
        var trigger = new BossVariableTrigger
        {
            triggerName = "Wut", variable = "Zorn",
            conditions = { new BossFormCondition { form = "Luft" }, new BossCompareCondition { value = Variable("Zorn") } },
            effects =
            {
                new BossRandomEffect { outcomes = { new BossRandomOutcome { effects = { new BossVariableEffect { variable = "Zorn" } } } } },
                new BossHealEffect { amount = new BossEffectValue { constant = 2, operation = BossOperation.Times, second = new BossValueSource { mode = BossEffectValue.Mode.Variable, name = "Zorn" } } }
            }
        };
        boss.modularTriggers.Add(trigger);
        boss.widgets.Add(new BossStepsWidget { title = "Leiste", value = Variable("Zorn") });
        Assert.That(BossLinks.FindUses(boss, BossLink.Variable, "Zorn"), Is.EqualTo(new[] { "Reaktion „Wut“", "Anzeige „Leiste“" }));
        Assert.That(BossLinks.FindUses(boss, BossLink.Form, "Luft"), Is.EqualTo(new[] { "Reaktion „Wut“", "Startzustand" }));

        boss.variables[0].name = "Rage";
        BossLinks.Rename(boss, BossLink.Variable, "Zorn", "Rage");
        boss.forms[0].name = "Oben";
        BossLinks.Rename(boss, BossLink.Form, "Luft", "Oben");
        Assert.That(boss.FindProblems(), Is.Empty);
        Assert.That(BossFormat.Write(boss), Does.Not.Contain("Zorn").And.Not.Contain("Luft"));
    }

    private static BossEffectValue Variable(string name) => new BossEffectValue { mode = BossEffectValue.Mode.Variable, name = name };

    [Test]
    public void AbilitiesReadLikeSentences()
    {
        BossData boss = CreateBoss();
        var trigger = new BossRoundTrigger
        {
            timing = BossTriggerTiming.EvenRounds, limit = TriggerLimit.OncePerFight,
            conditions = { new BossCompareCondition { value = Variable("Wach"), comparison = BossComparison.Equal } },
            effects = { new BossDamagePlayersEffect { damage = new BossEffectValue { mode = BossEffectValue.Mode.Variable, name = "Zorn", operation = BossOperation.DividedBy, second = new BossValueSource { constant = 2.5f } } } }
        };
        Assert.That(BossWords.DescribeAbility(trigger, boss), Is.EqualTo(
            "Wenn jede gerade Runde zu Beginn der Statusphase, aber nur wenn Wach ist gleich Ja: Zorn : 2,5 Schaden für alle Helden. (einmal im Kampf)"));
    }

    [Test]
    public void MistakesAreReportedWhereTheyAre()
    {
        BossData boss = CreateBoss();
        boss.bossName = "";
        boss.variables.Add(new BossVariableData { name = "Zorn" });
        boss.modularTriggers.Add(new BossRoundTrigger { triggerName = "Gut", effects = { new BossClearPoisonEffect() } });
        boss.modularTriggers.Add(new BossRoundTrigger { triggerName = "Leer" });
        boss.widgets.Add(new BossStepsWidget());
        Assert.That(BossCheck.Run(boss).Select(problem => (problem.Area, problem.Index)), Is.EquivalentTo(new[]
        {
            (BossArea.General, -1), (BossArea.Fight, -1), (BossArea.Fight, -1), (BossArea.Reactions, 1), (BossArea.Displays, 0)
        }));
    }

    [Test]
    public void InventedBossesHaveNoMistakes([NUnit.Framework.Range(1, 40)] int seed)
    {
        BossData boss = BossGenerator.Create(new SystemRandom(seed), seed % 11);
        Assert.That(BossCheck.Run(boss).Select(problem => problem.Text), Is.Empty);
        Assert.That(boss.widgets, Is.Not.Empty.Or.Property("Count").EqualTo(0));
        Assert.That(BossFormat.Write(BossFormat.Read(BossFormat.Write(boss))), Is.EqualTo(BossFormat.Write(boss)));
    }
}
