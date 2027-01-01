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

    [TextSource] private static readonly Theme[] Themes =
    {
        new Theme { Status = StatusEffectType.Poison, Mark = ShieldMark.Poison, Adjectives = new[] { "giftige", "faulige", "ätzende" }, Attacks = new[] { "Giftbiss", "Säurespritzer" }, Rain = "Giftwolke" },
        new Theme { Status = StatusEffectType.Fire, Mark = ShieldMark.Fire, Adjectives = new[] { "glühende", "lodernde", "rußige" }, Attacks = new[] { "Flammenhieb", "Glutspucke" }, Rain = "Feuerregen" },
        new Theme { Status = StatusEffectType.Panic, Mark = ShieldMark.Panic, Adjectives = new[] { "heulende", "grausige", "schreckliche" }, Attacks = new[] { "Schattengriff", "Schrei" }, Rain = "Angstschrei" },
        new Theme { Status = StatusEffectType.Paralysis, Mark = ShieldMark.Paralysis, Adjectives = new[] { "steinerne", "frostige", "starre" }, Attacks = new[] { "Steinfaust", "Eisblick" }, Rain = "Kältewelle" },
        new Theme { Status = StatusEffectType.Curse, Mark = ShieldMark.Curse, Adjectives = new[] { "verfluchte", "uralte", "finstere" }, Attacks = new[] { "Fluchklaue", "Seelenstich" }, Rain = "Fluchgesang" }
    };

    [TextSource] private static readonly string[] Creatures =
    {
        "Der {0} Golem", "Die {0} Spinne", "Das {0} Auge", "Der {0} Wurm", "Die {0} Hydra", "Der {0} Ritter", "Das {0} Gespenst", "Die {0} Krähe", "Der {0} Bär", "Die {0} Königin"
    };

    [TextSource] private static readonly string[] PlainAttacks = { "Prankenhieb", "Schwerer Schlag", "Tritt", "Rammstoß", "Peitschenhieb" };

    [TextSource] private static readonly string[] Legends =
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
        boss.bossName = string.Format(Texts.Get(Creatures[creature]), Texts.Get(Pick(random, theme.Adjectives)));
        boss.rank = rank;
        boss.maxHP = 45 + rank * 4;
        boss.healthForHeroes = 2;
        boss.enrageRound = random.Range(4, 7);
        boss.attackPerDifficulty = 1;
        boss.enrageAttack = 2 + rank / 5;
        boss.attackSelection = BossAttackSelection.OnePerHero;
        boss.legend = string.Format(Texts.Get(Pick(random, Legends)), boss.bossName);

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
        Add(boss, new BossMarkedShieldTrigger { mark = theme.Mark }, GetShieldName(theme.Status), Texts.Get("Das Schild zerbricht, aber etwas bleibt an dir hängen."),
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
        boss.variables.Add(new BossVariableData { name = Texts.Get("Zorn"), hasLimits = true, max = 8 });
        BossTrigger hit = Add(boss, new BossHitReactionTrigger { hitThreshold = 4 }, Texts.Get("Gereizt"), Texts.Get("Das hat gesessen. Der Zorn wächst."), Change(Texts.Get("Zorn"), BossVariableChange.Add, 1));
        hit.limit = TriggerLimit.OncePerHeroAndRound;
        Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.EvenRounds }, Texts.Get("Wutausbruch"), Texts.Get("Der ganze Zorn bricht heraus."),
            new BossDamagePlayersEffect { damage = Variable(Texts.Get("Zorn")) }, Change(Texts.Get("Zorn"), BossVariableChange.SetTo, 0));
        boss.widgets.Add(new BossStepsWidget { title = Texts.Get("Zorn"), symbol = BossWidgetSymbol.Claw, color = BossWidgetColor.Red, steps = 8, value = Variable(Texts.Get("Zorn")), hint = Texts.Get("Gerade Runde: {zahl} Schaden für alle"), hintValue = Variable(Texts.Get("Zorn")) });
        boss.tips = Texts.Get("Starke Treffer machen den Boss zornig. Teilt euren Schaden gut ein, bevor eine gerade Runde endet.");
    }

    // A countdown the heroes can hold up with breaking shields.
    private static void AddBomb(BossData boss, int rank)
    {
        boss.variables.Add(new BossVariableData { name = Texts.Get("Ausbruch in"), start = 3, hasLimits = true, max = 9 });
        Add(boss, new BossRoundTrigger(), Texts.Get("Es brodelt"), Texts.Get("Der Ausbruch rückt näher."), Change(Texts.Get("Ausbruch in"), BossVariableChange.Subtract, 1));
        boss.shieldRules.markedShields = 2;
        boss.shieldRules.marks.Add(ShieldMark.Special);
        Add(boss, new BossMarkedShieldTrigger { mark = ShieldMark.Special }, Texts.Get("Aufgehalten"), Texts.Get("Ihr habt euch etwas Zeit verschafft."), Change(Texts.Get("Ausbruch in"), BossVariableChange.Add, 1));
        Add(boss, new BossVariableTrigger { variable = Texts.Get("Ausbruch in"), direction = BossVariableDirection.Falls, reaches = 0 }, Texts.Get("Ausbruch"), Texts.Get("Jetzt bricht alles auf einmal heraus!"),
            Damage(6 + rank / 2, BossTargetMode.AllPlayers), Change(Texts.Get("Ausbruch in"), BossVariableChange.SetTo, 3));
        boss.widgets.Add(new BossCountdownWidget { title = Texts.Get("Ausbruch"), symbol = BossWidgetSymbol.Time, color = BossWidgetColor.Orange, value = Variable(Texts.Get("Ausbruch in")), hint = Texts.Get("Runden") });
        boss.tips = Texts.Get("Ein zerbrochenes Schild mit dem Stern schiebt den Ausbruch eine Runde hinaus.");
    }

    // At half health another state begins.
    private static void AddSecondFace(BossData boss, Theme theme)
    {
        boss.forms.Add(new BossFormData { name = Texts.Get("Entfesselt"), attackBonus = 1, shields = new BossShieldSet { melee = 3, ranged = 3, magic = 3 }, shieldRules = { variation = 1 } });
        Add(boss, new BossHealthTrigger { hpAtOrBelow = 50, unit = HealthUnit.Percent, immediately = true }, Texts.Get("Entfesselt"), Texts.Get("Die Maske fällt. Jetzt wird es ernst."),
            new BossEnterFormEffect { form = Texts.Get("Entfesselt") }, Status(theme.Status, 1, BossTargetMode.AllPlayers));
        Add(boss, new BossRoundTrigger(), Texts.Get("Rasende Hiebe"), Texts.Get("Ohne Maske kennt der Boss kein Halten."), Damage(2, BossTargetMode.AllPlayers))
            .conditions.Add(new BossFormCondition { form = Texts.Get("Entfesselt") });
        boss.tips = Texts.Get("Unter der Hälfte der Leben wird der Boss stärker, aber seine Schilde werden kleiner. Spart euch gute Karten dafür auf.");
    }

    // A shell that takes the damage until it bursts.
    private static void AddArmour(BossData boss, int rank)
    {
        boss.parts.Add(new BossPartData { name = Texts.Get("Panzer"), health = 10 + rank, rule = BossPartRule.Blocks, damageToBoss = 2 });
        Add(boss, new BossPartTrigger { part = Texts.Get("Panzer") }, Texts.Get("Panzer gesprengt"), Texts.Get("Der Panzer springt auf. Darunter ist der Boss ganz weich."),
            new BossAttackDownEffect { amount = Number(1) }, new BossLoseHealthEffect { amount = Number(4) });
        boss.widgets.Add(new BossBarWidget { title = Texts.Get("Panzer"), symbol = BossWidgetSymbol.Shield, color = BossWidgetColor.Grey, value = new BossEffectValue { mode = BossEffectValue.Mode.PartHealth, name = Texts.Get("Panzer") } });
        boss.tips = Texts.Get("Solange der Panzer hält, verliert der Boss kaum Leben. Sprengt ihn zuerst.");
    }

    // Grows by half every round, and fire cards of the boss use it.
    private static void AddHeat(BossData boss)
    {
        boss.variables.Add(new BossVariableData { name = Texts.Get("Hitze"), type = BossVariableType.Decimal, start = 1, hasLimits = true, max = 9 });
        Add(boss, new BossRoundTrigger(), Texts.Get("Hitzewelle"), Texts.Get("Es wird immer heißer."), Change(Texts.Get("Hitze"), BossVariableChange.Multiply, 1.5f),
            new BossDamagePlayersEffect { damage = Variable(Texts.Get("Hitze")), targetMode = BossTargetMode.RandomPlayer });
        BossTrigger cool = Add(boss, new BossCardPlayedTrigger { kind = BossCardKind.Healing }, Texts.Get("Abkühlung"), Texts.Get("Die Heilung kühlt die Luft ab."), Change(Texts.Get("Hitze"), BossVariableChange.Divide, 2));
        cool.limit = TriggerLimit.OncePerRound;
        boss.widgets.Add(new BossBarWidget { title = Texts.Get("Hitze"), symbol = BossWidgetSymbol.Fire, color = BossWidgetColor.Orange, value = Variable(Texts.Get("Hitze")), max = 9, hint = Texts.Get("Eine Heilung halbiert sie") });
        boss.tips = Texts.Get("Die Hitze steigt jede Runde. Eine Heilung pro Runde halbiert sie.");
    }

    private static void AddFlight(BossData boss, int rank)
    {
        boss.forms.Add(new BossFormData { name = Texts.Get("In der Luft"), immuneTo = { DamageType.Melee }, shields = new BossShieldSet { ranged = 2, magic = 2 } });
        boss.parts.Add(new BossPartData { name = Texts.Get("Flügel"), health = 8 + rank, form = Texts.Get("In der Luft") });
        Add(boss, new BossRoundTrigger { phase = GamePhase.Planning }, Texts.Get("Abheben"), Texts.Get("Der Boss schwingt sich in die Luft. Nahkampf erreicht ihn nicht mehr."),
                new BossPartEffect { part = Texts.Get("Flügel"), change = BossPartChange.Restore }, new BossEnterFormEffect { form = Texts.Get("In der Luft") })
            .conditions.Add(new BossRoundCondition { from = 2, cycle = 3, position = 2 });
        Add(boss, new BossPartTrigger { part = Texts.Get("Flügel") }, Texts.Get("Absturz"), Texts.Get("Der Boss fällt euch vor die Füße."), new BossEnterFormEffect(), new BossLoseHealthEffect { amount = Number(5) });
        boss.widgets.Add(new BossBarWidget
        {
            title = Texts.Get("Flügel"), symbol = BossWidgetSymbol.Ranged, color = BossWidgetColor.Blue, hint = Texts.Get("Nur Fernkampf und Magie treffen"),
            value = new BossEffectValue { mode = BossEffectValue.Mode.PartHealth, name = Texts.Get("Flügel") }, conditions = { new BossFormCondition { form = Texts.Get("In der Luft") } }
        });
        boss.tips = Texts.Get("In der Luft treffen nur Fernkampf und Magie. Holt ihn herunter, dann verliert er Leben.");
    }

    // Smaller abilities, each at most once.
    private static void AddMore(BossData boss, Theme theme, IRandom random, int rank)
    {
        var ideas = new List<Action>
        {
            () => Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.OddRounds }, theme.Rain, Texts.Get("Niemand bleibt verschont."), Status(theme.Status, 1, BossTargetMode.AllPlayers)),
            () => Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.OddRounds }, Texts.Get("Jagd auf den Stärksten"), Texts.Get("Der Boss sucht sich den größten Gegner."), Damage(4 + rank / 3, BossTargetMode.MostHealth)),
            () => Add(boss, new BossHeroHurtTrigger(), Texts.Get("Blutdurst"), Texts.Get("Jede Wunde stärkt den Boss."), new BossHealEffect { amount = Number(2 + rank / 3) }),
            () => Add(boss, new BossCardPlayedTrigger { kind = BossCardKind.ExtraAction }, Texts.Get("Zu schnell"), Texts.Get("Hast macht Fehler."), Damage(2, BossTargetMode.ActivePlayer)),
            () => Add(boss, new BossRoundTrigger { phase = GamePhase.Planning, fromRound = 3 }, Texts.Get("Harte Schale"), Texts.Get("Neue Schichten wachsen über die Schilde."), new BossShieldChangeEffect { amount = Number(1) }),
            () => Add(boss, new BossRoundTrigger { timing = BossTriggerTiming.EvenRounds }, Texts.Get("Harte Wahl"), Texts.Get("Der Boss lässt euch wählen. Nett ist das nicht."), new BossChoiceEffect
            {
                question = Texts.Get("Was gibst du her?"),
                options =
                {
                    new BossChoiceOption { text = Texts.Get("1 Handkarte ablegen"), effects = { new BossCardsEffect { action = BossCardAction.DiscardFromHand, cards = Number(1), targetMode = BossTargetMode.ActivePlayer } } },
                    new BossChoiceOption { text = Texts.Get("3 Leben verlieren"), effects = { Damage(3, BossTargetMode.ActivePlayer) } }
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
        return name.EndsWith("ung") ? Texts.Format($"{name}sschild") : Texts.Format($"{name}schild");
    }

    private static BossEffectValue Number(float value) => new BossEffectValue { constant = value };
    private static BossEffectValue Variable(string name) => new BossEffectValue { mode = BossEffectValue.Mode.Variable, name = name };
    private static BossEffect Damage(int amount, BossTargetMode target) => new BossDamagePlayersEffect { damage = Number(amount), targetMode = target };
    private static BossEffect Status(StatusEffectType type, int tokens, BossTargetMode target) => new BossStatusPlayersEffect { statusEffect = type, tokens = Number(tokens), targetMode = target };
    private static BossEffect Change(string variable, BossVariableChange change, float amount) => new BossVariableEffect { variable = variable, change = change, amount = Number(amount) };
    private static T Pick<T>(IRandom random, IReadOnlyList<T> items) => items[random.Range(0, items.Count)];
}
