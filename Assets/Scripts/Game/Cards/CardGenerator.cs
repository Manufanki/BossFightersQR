using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Thinks up a loot card. Every effect costs points, and more stars have more of them. The prices
// follow the loot of the game: one star is an attack of 3 with a further action.
public static class CardGenerator
{
    private const float BasePoints = 5;
    private const float PointsPerStar = 0.3f;
    private const float LeastForMain = 2;

    private sealed class Main
    {
        public Func<int, CardEffect> Create;
        public float Price = 1;
        public string[] Nouns;
    }

    [TextSource] private static readonly string[] Beginnings = { "Glut", "Frost", "Sturm", "Mond", "Schatten", "Runen", "Donner", "Nebel", "Sternen", "Dornen", "Drachen", "Geister" };

    [TextSource] private static readonly Main[] Mains =
    {
        new Main { Create = number => new AttackCardEffect { damageType = DamageType.Melee, damage = Fixed(number) }, Nouns = new[] { "klinge", "hammer", "axt" } },
        new Main { Create = number => new AttackCardEffect { damageType = DamageType.Ranged, damage = Fixed(number) }, Nouns = new[] { "bogen", "pfeil", "speer" } },
        new Main { Create = number => new AttackCardEffect { damageType = DamageType.Magic, damage = Fixed(number) }, Nouns = new[] { "stab", "kugel", "rune" } },
        new Main { Create = number => new ProtectionCardEffect { protection = Fixed(number), targetMode = TargetMode.OnePlayer }, Nouns = new[] { "schild", "panzer", "helm" } },
        new Main { Create = number => new HealCardEffect { healing = Fixed(number), targetMode = TargetMode.OnePlayer }, Price = 0.8f, Nouns = new[] { "trank", "kelch", "kraut" } },
        new Main { Create = number => new ShieldStrikeCardEffect { damage = Fixed(number) }, Price = 1.1f, Nouns = new[] { "falle", "ramme", "säge" } }
    };

    private static readonly (float Price, Func<CardEffect> Create)[] Extras =
    {
        (2.5f, () => new LightningCardEffect { additionalActions = 1 }),
        (1.5f, () => new DrawCardEffect { cardsToDraw = Fixed(1), targetMode = TargetMode.OnePlayer }),
        (1.2f, () => new RemoveStatusCardEffect { tokensToRemove = Fixed(1), targetMode = TargetMode.OnePlayer }),
        (1.6f, () => new HealCardEffect { healing = Fixed(2), targetMode = TargetMode.OnePlayer }),
        (2f, () => new ProtectionCardEffect { protection = Fixed(2), targetMode = TargetMode.OnePlayer }),
        (2f, () => new AttackCardEffect { damageType = DamageType.Poison, damage = Fixed(1) }),
        (3.5f, () => new ExtraTurnCardEffect { targetMode = TargetMode.OnePlayer }),
        (-1.5f, () => new HealCardEffect { healing = Fixed(-2), targetMode = TargetMode.ActivePlayer })
    };

    private static EffectValue Fixed(int number) => new EffectValue { constant = number };

    // Also returns the card of the game whose drawing fits.
    public static (CardData Card, string Template) Create(IRandom random, int stars, IEnumerable<CardData> cards)
    {
        var card = ScriptableObject.CreateInstance<CardData>();
        card.lootStars = stars;
        Main main = Pick(Mains, random);
        float points = BasePoints + PointsPerStar * stars;
        // Two effects of the same kind would look like a mistake.
        Type kind = main.Create(1).GetType();
        (float Price, Func<CardEffect> Create)[] extras = Extras.Where(extra => points - extra.Price >= LeastForMain && extra.Create().GetType() != kind).ToArray();
        (float price, Func<CardEffect> createExtra) = Pick(extras, random);
        CardEffect mainEffect = main.Create(Mathf.Max(1, Mathf.RoundToInt((points - price) / main.Price)));
        card.effects.Add(mainEffect);
        card.effects.Add(createExtra());
        card.cardName = Texts.Format($"{Texts.Get(Pick(Beginnings, random))}{Texts.Get(Pick(main.Nouns, random))}");

        CardData[] drawn = cards.Where(other => other != null && other.picture != null && other.lootStars > 0 && IsAlike(other.effects.FirstOrDefault(), mainEffect)).ToArray();
        return (card, drawn.Length > 0 ? Pick(drawn, random).name : string.Empty);
    }

    private static bool IsAlike(CardEffect one, CardEffect other) => one != null && one.GetType() == other.GetType()
        && (!(one is AttackCardEffect attack) || attack.damageType == ((AttackCardEffect)other).damageType);

    private static T Pick<T>(IReadOnlyList<T> all, IRandom random) => all[random.Range(0, all.Count)];
}
