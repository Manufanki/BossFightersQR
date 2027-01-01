using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// A boss nobody designed: every class of the construction kit with random values. It may be
// unfair or pointless, but the simulation has to cope with it.
public static class RandomBoss
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public;
    private static readonly string[] Names = { "Kopf", "Flug", "Zorn" };

    private static readonly Dictionary<Type, Type[]> Kinds = new[] { typeof(BossTrigger), typeof(BossCondition), typeof(BossEffect) }
        .ToDictionary(type => type, type => type.Assembly.GetTypes().Where(other => other.IsSubclassOf(type) && !other.IsAbstract).OrderBy(other => other.Name, StringComparer.Ordinal).ToArray());

    public static BossData Create(int seed)
    {
        var random = new Random(seed);
        var boss = new BossData
        {
            name = "Zufall " + seed, bossName = "Zufallsboss " + seed,
            maxHP = random.Next(20, 120), healthForHeroes = random.Next(0, 5), rank = random.Next(0, 11),
            enrageRound = random.Next(0, 8), attackPerDifficulty = random.Next(0, 3),
            initialShields = new BossShieldSet { melee = random.Next(0, 9), ranged = random.Next(0, 9), magic = random.Next(0, 9) },
            shieldRules = (BossShieldRules)CreateObject(typeof(BossShieldRules), random, 0),
            startForm = random.Next(2) == 0 ? "" : "Flug"
        };
        for (int i = random.Next(1, 5); i > 0; i--)
            boss.attacks.Add(CreateAttack(random));
        boss.forms.Add(new BossFormData { name = "Flug", maxHP = random.Next(3) == 0 ? random.Next(1, 60) : 0, attackBonus = random.Next(-2, 4) });
        if (random.Next(2) == 0)
            boss.forms[0].immuneTo.Add((DamageType)random.Next(0, 4));
        boss.parts.Add((BossPartData)CreateObject(typeof(BossPartData), random, 0));
        boss.parts[0].name = "Kopf";
        boss.parts[0].health = random.Next(1, 20);
        boss.parts[0].form = "";
        if (random.Next(2) == 0)
        {
            boss.variables.Add((BossVariableData)CreateObject(typeof(BossVariableData), random, 0));
            boss.variables[0].name = "Zorn";
        }
        for (int i = random.Next(0, 6); i > 0; i--)
            boss.modularTriggers.Add((BossTrigger)CreateObject(Pick(Kinds[typeof(BossTrigger)], random), random, 0));
        return boss;
    }

    // Attacks with the same name on purpose.
    private static BossAttack CreateAttack(Random random)
    {
        var attack = (BossAttack)CreateObject(typeof(BossAttack), random, 0);
        attack.name = "Hieb";
        attack.minDamage = random.Next(0, 6);
        attack.maxDamage = attack.minDamage + random.Next(0, 6);
        attack.statusTokens = random.Next(1, 4);
        attack.weight = random.Next(1, 4);
        attack.minDifficulty = Difficulty.Beginner;
        attack.fromRound = 1;
        attack.description = "";
        return attack;
    }

    private static object CreateObject(Type type, Random random, int depth)
    {
        object result = Activator.CreateInstance(type);
        foreach (FieldInfo field in type.GetFields(Fields).Where(field => !field.IsStatic))
            field.SetValue(result, CreateValue(field.FieldType, random, depth));
        return result;
    }

    private static object CreateValue(Type type, Random random, int depth)
    {
        if (type == typeof(string))
            return Pick(Names, random);
        if (type == typeof(bool))
            return random.Next(2) == 0;
        if (type == typeof(int))
            return random.Next(0, 6);
        if (type == typeof(float))
            return random.Next(0, 24) / 4f;
        if (type.IsEnum)
            return Pick(Enum.GetValues(type).Cast<object>().ToArray(), random);
        if (type.IsGenericType)
        {
            var list = (IList)Activator.CreateInstance(type);
            Type item = type.GetGenericArguments()[0];
            int count = item == typeof(BossCondition) ? random.Next(3) == 0 ? 1 : 0 : depth > 2 ? 0 : random.Next(1, 3);
            for (int i = 0; i < count; i++)
                list.Add(Kinds.TryGetValue(item, out Type[] kinds) ? CreateObject(Pick(kinds, random), random, depth + 1)
                    : item.IsEnum ? CreateValue(item, random, depth) : CreateObject(item, random, depth + 1));
            return list;
        }
        return type.IsClass || type.IsValueType ? CreateObject(type, random, depth + 1) : null;
    }

    private static T Pick<T>(T[] items, Random random) => items[random.Next(items.Length)];
}
