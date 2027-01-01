using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The creatures in the names of invented bosses, in the same order.
public enum BossCreature { Golem, Spider, Eye, Worm, Hydra, Knight, Ghost, Crow, Bear, Queen }

// What an invented boss is about, for its picture.
public struct BossIdea
{
    public BossCreature Creature;
    public StatusEffectType Status;
}

// Invents a boss that makes sense: a theme, attacks that fit its rank, one idea of its own with a
// display, and a few more abilities. How hard it really is decides BossBalancer afterwards.
public static class BossGenerator
{
    private sealed class Theme
    {
        public StatusEffectType Status;
        public ShieldMark Mark;
        public string[] Adjectives;
        public string[] Attacks;
        public string Rain;
    }

    private static readonly Theme[] Themes =
    {
        new Theme { Status = StatusEffectType.Poison, Mark = ShieldMark.Poison, Adjectives = new[] { "giftige", "faulige", "ätzende" }, Attacks = new[] { "Giftbiss", "Säurespritzer" }, Rain = "Giftwolke" },
        new Theme { Status = StatusEffectType.Fire, Mark = ShieldMark.Fire, Adjectives = new[] { "glühende", "lodernde", "rußige" }, Attacks = new[] { "Flammenhieb", "Glutspucke" }, Rain = "Feuerregen" },
        new Theme { Status = StatusEffectType.Panic, Mark = ShieldMark.Panic, Adjectives = new[] { "heulende", "grausige", "schreckliche" }, Attacks = new[] { "Schattengriff", "Schrei" }, Rain = "Angstschrei" },
        new Theme { Status = StatusEffectType.Paralysis, Mark = ShieldMark.Paralysis, Adjectives = new[] { "steinerne", "frostige", "starre" }, Attacks = new[] { "Steinfaust", "Eisblick" }, Rain = "Kältewelle" },
        new Theme { Status = StatusEffectType.Curse, Mark = ShieldMark.Curse, Adjectives = new[] { "verfluchte", "uralte", "finstere" }, Attacks = new[] { "Fluchklaue", "Seelenstich" }, Rain = "Fluchgesang" }
    };

    private static readonly string[] Creatures =
    {
        "Der {0} Golem", "Die {0} Spinne", "Das {0} Auge", "Der {0} Wurm", "Die {0} Hydra", "Der {0} Ritter", "Das {0} Gespenst", "Die {0} Krähe", "Der {0} Bär", "Die {0} Königin"
    };

    private static readonly string[] PlainAttacks = { "Prankenhieb", "Schwerer Schlag", "Tritt", "Rammstoß", "Peitschenhieb" };

    private static readonly string[] Legends =
    {
        "{0} war plötzlich da, und niemand weiß, woher. Sicher ist nur: Wer diesen Ort betritt, bleibt nicht lange allein.",
        "{0} schlief hundert Jahre. Dann hat jemand zu laut gelacht.",
        "Die Leute im Dorf nennen den Namen nur leise. {0} hat nämlich sehr gute Ohren."
    };

    public static BossData Create(IRandom random, int rank) => Create(random, rank, out _);

    public static BossData Create(IRandom random, int rank, out BossIdea idea)
    {
        rank = Mathf.Clamp(rank, 0, HeroGroup.MaxRank);
        Theme theme = Pick(random, Themes);
        var boss = ScriptableObject.CreateInstance<BossData>();
        int creature = random.Range(0, Creatures.Length);
        idea = new BossIdea { Creature = (BossCreature)creature, Status = theme.Status };
        boss.bossName = string.Format(Creatures[creature], Pick(random, theme.Adjectives));
        boss.rank = rank;
        boss.maxHP = 45 + rank * 4;
        boss.healthForHeroes = 2;
        boss.enrageRound = random.Range(4, 7);
        boss.attackPerDifficulty = 1;
        boss.enrageAttack = 2 + rank / 5;
        boss.attackSelection = BossAttackSelection.OnePerHero;
        boss.legend = string.Format(Pick(random, Legends), boss.bossName);

        AddShields(boss, theme, random, rank);
        AddAttacks(boss, theme, random, rank);
        AddIdea(boss, theme, random, rank);
        AddMore(boss, theme, random, rank);

        boss.abilities = BossWords.DescribeAbilities(boss);
        return boss;
    }

    private static void AddShields(BossData boss, Theme theme, IRandom random, int rank)
    {
        int shield = 3 + rank / 3;
        boss.initialShields = new BossShieldSet { melee = shield + random.Range(0, 3), ranged = shield + random.Range(0, 3), magic = shield + random.Range(0, 3) };
        boss.shieldRules.variation = 1;
        boss.shieldRules.scalesWithHeroes = true;
        boss.shieldRules.markedShields = 1;
        boss.shieldRules.marks.Add(theme.Mark);
        Add(boss, new BossMarkedShieldTrigger { mark = theme.Mark }, GetShieldName(theme.Status), "Das Schild zerbricht, aber etwas bleibt an dir hängen.",
            Status(theme.Status, 1, BossTargetMode.ActivePlayer));
    }

    private static void AddAttacks(BossData boss, Theme theme, IRandom random, int rank)
    {
        int low = 3 + rank / 3;
        string plain = Pick(random, PlainAttacks);
        boss.attacks.Add(new BossAttack { name = plain, minDamage = low + 1, maxDamage = low + 3, weight = 2 });
        boss.attacks.Add(new BossAttack { name = theme.Attacks[0], minDamage = low, maxDamage = low + 2, statusEffect = theme.Status });
        boss.attacks.Add(new BossAttack { name = theme.Attacks[1], minDamage = Math.Max(1, low - 1), maxDamage = low + 1, statusEffect = theme.Status, weight = 2 });
    }

    // What makes this boss different from the others.
    private static void AddIdea(BossData boss, Theme theme, IRandom random, int rank)
    {
        switch (random.Range(0, 6))
        {
            case 0: AddRage(boss); break;
            case 1: AddBomb(boss, rank); break;
            case 2: AddSecondFace(boss, theme); break;
            case 3: AddArmour(boss, rank); break;
            case 4: AddHeat(boss); break;
            default: AddFlight(boss, rank); break;
        }
    }

    // Strong hits fill a bar that turns into damage.
    private static void AddRage(BossData boss)
    {
        boss.variables.Add(new BossVariableData { name = "Zorn", hasLimits = true, max = 8 });
        BossTrigger hit = Add(boss, new BossHitReactionTrigger { hitThreshold = 4 }, "Gereizt", "Das hat gesessen. Der Zorn wächst.", Change("Zorn", BossVariableChange.Add, 1));
        hit.limit = TriggerLimit.OncePerHeroAndRound;
        Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.EvenRounds }, "Wutausbruch", "Der ganze Zorn bricht heraus.",
            new BossDamagePlayersEffect { damage = Variable("Zorn") }, Change("Zorn", BossVariableChange.SetTo, 0));
        boss.widgets.Add(new BossStepsWidget { title = "Zorn", symbol = BossWidgetSymbol.Claw, color = BossWidgetColor.Red, steps = 8, value = Variable("Zorn"), hint = "Gerade Runde: {zahl} Schaden für alle", hintValue = Variable("Zorn") });
        boss.tips = "Starke Treffer machen den Boss zornig. Teilt euren Schaden gut ein, bevor eine gerade Runde endet.";
    }

    // A countdown the heroes can hold up with breaking shields.
    private static void AddBomb(BossData boss, int rank)
    {
        boss.variables.Add(new BossVariableData { name = "Ausbruch in", start = 3, hasLimits = true, max = 9 });
        Add(boss, new BossRoundTrigger(), "Es brodelt", "Der Ausbruch rückt näher.", Change("Ausbruch in", BossVariableChange.Subtract, 1));
        boss.shieldRules.markedShields = 2;
        boss.shieldRules.marks.Add(ShieldMark.Special);
        Add(boss, new BossMarkedShieldTrigger { mark = ShieldMark.Special }, "Aufgehalten", "Ihr habt euch etwas Zeit verschafft.", Change("Ausbruch in", BossVariableChange.Add, 1));
        Add(boss, new BossVariableTrigger { variable = "Ausbruch in", direction = BossVariableDirection.Falls, reaches = 0 }, "Ausbruch", "Jetzt bricht alles auf einmal heraus!",
            Damage(6 + rank / 2, BossTargetMode.AllPlayers), Change("Ausbruch in", BossVariableChange.SetTo, 3));
        boss.widgets.Add(new BossCountdownWidget { title = "Ausbruch", symbol = BossWidgetSymbol.Time, color = BossWidgetColor.Orange, value = Variable("Ausbruch in"), hint = "Runden" });
        boss.tips = "Ein zerbrochenes Schild mit dem Stern schiebt den Ausbruch eine Runde hinaus.";
    }

    // At half health another state begins.
    private static void AddSecondFace(BossData boss, Theme theme)
    {
        boss.forms.Add(new BossFormData { name = "Entfesselt", attackBonus = 1, shields = new BossShieldSet { melee = 3, ranged = 3, magic = 3 }, shieldRules = { variation = 1 } });
        Add(boss, new BossHealthTrigger { hpAtOrBelow = 50, unit = HealthUnit.Percent, immediately = true }, "Entfesselt", "Die Maske fällt. Jetzt wird es ernst.",
            new BossEnterFormEffect { form = "Entfesselt" }, Status(theme.Status, 1, BossTargetMode.AllPlayers));
        Add(boss, new BossRoundTrigger(), "Rasende Hiebe", "Ohne Maske kennt der Boss kein Halten.", Damage(2, BossTargetMode.AllPlayers))
            .conditions.Add(new BossFormCondition { form = "Entfesselt" });
        boss.tips = "Unter der Hälfte der Leben wird der Boss stärker, aber seine Schilde werden kleiner. Spart euch gute Karten dafür auf.";
    }

    // A shell that takes the damage until it bursts.
    private static void AddArmour(BossData boss, int rank)
    {
        boss.parts.Add(new BossPartData { name = "Panzer", health = 10 + rank, rule = BossPartRule.Blocks, damageToBoss = 2 });
        Add(boss, new BossPartTrigger { part = "Panzer" }, "Panzer gesprengt", "Der Panzer springt auf. Darunter ist der Boss ganz weich.",
            new BossAttackDownEffect { amount = Number(1) }, new BossLoseHealthEffect { amount = Number(4) });
        boss.widgets.Add(new BossBarWidget { title = "Panzer", symbol = BossWidgetSymbol.Shield, color = BossWidgetColor.Grey, value = new BossEffectValue { mode = BossEffectValue.Mode.PartHealth, name = "Panzer" } });
        boss.tips = "Solange der Panzer hält, verliert der Boss kaum Leben. Sprengt ihn zuerst.";
    }

    // Grows by half every round, and fire cards of the boss use it.
    private static void AddHeat(BossData boss)
    {
        boss.variables.Add(new BossVariableData { name = "Hitze", type = BossVariableType.Decimal, start = 1, hasLimits = true, max = 9 });
        Add(boss, new BossRoundTrigger(), "Hitzewelle", "Es wird immer heißer.", Change("Hitze", BossVariableChange.Multiply, 1.5f),
            new BossDamagePlayersEffect { damage = Variable("Hitze"), targetMode = BossTargetMode.RandomPlayer });
        BossTrigger cool = Add(boss, new BossCardPlayedTrigger { kind = BossCardKind.Healing }, "Abkühlung", "Die Heilung kühlt die Luft ab.", Change("Hitze", BossVariableChange.Divide, 2));
        cool.limit = TriggerLimit.OncePerRound;
        boss.widgets.Add(new BossBarWidget { title = "Hitze", symbol = BossWidgetSymbol.Fire, color = BossWidgetColor.Orange, value = Variable("Hitze"), max = 9, hint = "Eine Heilung halbiert sie" });
        boss.tips = "Die Hitze steigt jede Runde. Eine Heilung pro Runde halbiert sie.";
    }

    private static void AddFlight(BossData boss, int rank)
    {
        boss.forms.Add(new BossFormData { name = "In der Luft", immuneTo = { DamageType.Melee }, shields = new BossShieldSet { ranged = 2, magic = 2 } });
        boss.parts.Add(new BossPartData { name = "Flügel", health = 8 + rank, form = "In der Luft" });
        Add(boss, new BossRoundTrigger { phase = GamePhase.Planning }, "Abheben", "Der Boss schwingt sich in die Luft. Nahkampf erreicht ihn nicht mehr.",
                new BossPartEffect { part = "Flügel", change = BossPartChange.Restore }, new BossEnterFormEffect { form = "In der Luft" })
            .conditions.Add(new BossRoundCondition { from = 2, cycle = 3, position = 2 });
        Add(boss, new BossPartTrigger { part = "Flügel" }, "Absturz", "Der Boss fällt euch vor die Füße.", new BossEnterFormEffect(), new BossLoseHealthEffect { amount = Number(5) });
        boss.widgets.Add(new BossBarWidget
        {
            title = "Flügel", symbol = BossWidgetSymbol.Ranged, color = BossWidgetColor.Blue, hint = "Nur Fernkampf und Magie treffen",
            value = new BossEffectValue { mode = BossEffectValue.Mode.PartHealth, name = "Flügel" }, conditions = { new BossFormCondition { form = "In der Luft" } }
        });
        boss.tips = "In der Luft treffen nur Fernkampf und Magie. Holt ihn herunter, dann verliert er Leben.";
    }

    // Smaller abilities, each at most once.
    private static void AddMore(BossData boss, Theme theme, IRandom random, int rank)
    {
        var ideas = new List<Action>
        {
            () => Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.OddRounds }, theme.Rain, "Niemand bleibt verschont.", Status(theme.Status, 1, BossTargetMode.AllPlayers)),
            () => Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.OddRounds }, "Jagd auf den Stärksten", "Der Boss sucht sich den größten Gegner.", Damage(4 + rank / 3, BossTargetMode.MostHealth)),
            () => Add(boss, new BossHeroHurtTrigger(), "Blutdurst", "Jede Wunde stärkt den Boss.", new BossHealEffect { amount = Number(2 + rank / 3) }),
            () => Add(boss, new BossCardPlayedTrigger { kind = BossCardKind.ExtraAction }, "Zu schnell", "Hast macht Fehler.", Damage(2, BossTargetMode.ActivePlayer)),
            () => Add(boss, new BossRoundTrigger { phase = GamePhase.Planning, fromRound = 3 }, "Harte Schale", "Neue Schichten wachsen über die Schilde.", new BossShieldChangeEffect { amount = Number(1) }),
            () => Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.EvenRounds }, "Harte Wahl", "Der Boss lässt euch wählen. Nett ist das nicht.", new BossChoiceEffect
            {
                question = "Was gibst du her?",
                options =
                {
                    new BossChoiceOption { text = "1 Handkarte ablegen", effects = { new BossCardsEffect { action = BossCardAction.DiscardFromHand, cards = Number(1), targetMode = BossTargetMode.ActivePlayer } } },
                    new BossChoiceOption { text = "3 Leben verlieren", effects = { Damage(3, BossTargetMode.ActivePlayer) } }
                }
            })
        };
        for (int left = 2 + rank / 4; left > 0; left--)
        {
            int index = random.Range(0, ideas.Count);
            ideas[index]();
            ideas.RemoveAt(index);
        }
    }

    private static BossTrigger Add(BossData boss, BossTrigger trigger, string name, string text, params BossEffect[] effects)
    {
        trigger.triggerName = name;
        trigger.popupText = text;
        trigger.showEffects = true;
        trigger.effects.AddRange(effects);
        boss.modularTriggers.Add(trigger);
        return trigger;
    }

    private static string GetShieldName(StatusEffectType type)
    {
        string name = GameText.GetName(type);
        return name.EndsWith("ung") ? $"{name}sschild" : $"{name}schild";
    }

    private static BossEffectValue Number(float value) => new BossEffectValue { constant = value };
    private static BossEffectValue Variable(string name) => new BossEffectValue { mode = BossEffectValue.Mode.Variable, name = name };
    private static BossEffect Damage(int amount, BossTargetMode target) => new BossDamagePlayersEffect { damage = Number(amount), targetMode = target };
    private static BossEffect Status(StatusEffectType type, int tokens, BossTargetMode target) => new BossStatusPlayersEffect { statusEffect = type, tokens = Number(tokens), targetMode = target };
    private static BossEffect Change(string variable, BossVariableChange change, float amount) => new BossVariableEffect { variable = variable, change = change, amount = Number(amount) };
    private static T Pick<T>(IRandom random, IReadOnlyList<T> items) => items[random.Range(0, items.Count)];
}
