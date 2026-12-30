using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// The hero and class cards with their upgrades, and how they are found by QR code.
public class HeroCardTests
{
    private const string DatabasePath = "Assets/Resources/HeroCards/_HeroCardDatabase.asset";

    private readonly List<HeroCardData> _created = new List<HeroCardData>();

    [TearDown]
    public void DestroyCards()
    {
        foreach (HeroCardData card in _created)
            Object.DestroyImmediate(card);
        _created.Clear();
    }

    private HeroCardData Create(string qrId, HeroType hero, ClassType heroClass, int stars, int health)
    {
        HeroCardData card = ScriptableObject.CreateInstance<HeroCardData>();
        card.qrId = qrId;
        card.heroType = hero;
        card.classType = heroClass;
        card.stars = stars;
        card.health = health;
        _created.Add(card);
        return card;
    }

    [Test]
    public void UpgradesMayShareAQrCode()
    {
        HeroCardData second = Create("up", HeroType.Elf, ClassType.All, 5, 19);
        HeroCardData first = Create("up", HeroType.Elf, ClassType.All, 3, 14);
        HeroCardData basic = Create("base", HeroType.Elf, ClassType.All, 0, 14);
        HeroCardData mage = Create("mage", HeroType.All, ClassType.Mage, 0, 7);
        var registry = new HeroCardRegistry(new[] { second, first, basic, mage });

        Assert.That(registry.GetCards(HeroType.Elf), Is.EqualTo(new[] { basic, first, second }));
        Assert.That(registry.GetCards(ClassType.Mage), Is.EqualTo(new[] { mage }));
        Assert.That(registry.TryGet("up", out HeroType hero, out ClassType heroClass), Is.True);
        Assert.That((hero, heroClass), Is.EqualTo((HeroType.Elf, ClassType.All)));
        Assert.That(registry.TryGet("unknown", out hero, out heroClass), Is.False);
        Assert.That((hero, heroClass), Is.EqualTo((HeroType.All, ClassType.All)));
    }

    // One basic card and two upgrades, which share their effect, and with it the code.
    [Test]
    public void EveryHeroAndClassHasItsUpgrades()
    {
        HeroCardDatabase database = AssetDatabase.LoadAssetAtPath<HeroCardDatabase>(DatabasePath);
        var registry = new HeroCardRegistry(database.Cards);

        foreach (HeroType hero in new[] { HeroType.Dwarf, HeroType.Elf, HeroType.Troll, HeroType.Halfing })
            AssertUpgrades(registry.GetCards(hero), 0, 3, 5);
        foreach (ClassType heroClass in new[] { ClassType.Warrior, ClassType.Mage, ClassType.Rogue, ClassType.Druid })
            AssertUpgrades(registry.GetCards(heroClass), 0, 6, 8);
    }

    private static void AssertUpgrades(IReadOnlyList<HeroCardData> cards, params int[] stars)
    {
        Assert.That(cards.Select(card => card.stars), Is.EqualTo(stars), cards[0].cardName);
        Assert.That(cards[1].qrId, Is.EqualTo(cards[2].qrId).And.Not.EqualTo(cards[0].qrId), cards[0].cardName);
        Assert.That(cards[2].health, Is.GreaterThan(cards[1].health), cards[0].cardName);
        Assert.That(cards[1].health, Is.EqualTo(cards[0].health), cards[0].cardName);
    }

    // Health and hand limit are the sum of both cards; the abilities come with the upgrades.
    [TestCase(0, 21, 7, false, false)]
    [TestCase(2, 21, 7, false, false)]
    [TestCase(3, 21, 7, true, false)]
    [TestCase(5, 26, 7, true, false)]
    [TestCase(6, 26, 7, true, true)]
    [TestCase(8, 30, 7, true, true)]
    [TestCase(10, 30, 7, true, true)]
    public void TheRankOfTheGroupChoosesTheCards(int rank, int health, int handCards, bool hasHeroAbility, bool hasClassAbility)
    {
        HeroCardDatabase database = AssetDatabase.LoadAssetAtPath<HeroCardDatabase>(DatabasePath);
        var party = new Party();
        party.SetHero(HeroType.Elf);
        party.SetClass(ClassType.Mage);
        party.TapSeat(0);

        Player player = party.CreatePlayers(rank, new HeroCardRegistry(database.Cards)).Single();

        Assert.That((player.MaxHealth, player.HandLimit), Is.EqualTo((health, handCards)));
        Assert.That((player.Has(HeroType.Elf), player.Has(ClassType.Mage)), Is.EqualTo((hasHeroAbility, hasClassAbility)));
        player.SetTokens(StatusEffectType.Paralysis, 2);
        Assert.That(player.HandLimit, Is.EqualTo(handCards - 2));
        Assert.That(GameText.AddHandLimits("Zieht.", new[] { player, new Player(2) }), Is.EqualTo("Zieht.\nHandkarten: Elfen-Magier 5"));
    }

    [Test]
    public void EveryHeroCardIsComplete()
    {
        HeroCardDatabase database = AssetDatabase.LoadAssetAtPath<HeroCardDatabase>(DatabasePath);
        CardDatabase playingCards = AssetDatabase.LoadAssetAtPath<CardDatabase>("Assets/Resources/Cards/_CardDatabase.asset");

        Assert.That(database.Cards, Has.None.Null);
        Assert.That(database.Cards.Distinct().Count(), Is.EqualTo(AssetDatabase.FindAssets("t:HeroCardData").Length));
        foreach (HeroCardData card in database.Cards)
        {
            Assert.That(card.cardName, Is.Not.Empty);
            Assert.That(card.qrId, Is.Not.Empty, card.cardName);
            Assert.That(card.health, Is.Positive, card.cardName);
            Assert.That(card.handCards, Is.Positive, card.cardName);
            Assert.That(card.heroType == HeroType.All, Is.Not.EqualTo(card.classType == ClassType.All), card.cardName);
            // An upgrade adds an effect, the basic cards have none.
            Assert.That(string.IsNullOrEmpty(card.description), Is.EqualTo(card.stars == 0), card.cardName);
            Assert.That(playingCards.Cards.Any(other => other.qrId == card.qrId), Is.False, card.cardName);
        }
    }

    [Test]
    public void EveryCurseAndRuleCardIsComplete()
    {
        ReferenceCardDatabase database =
            AssetDatabase.LoadAssetAtPath<ReferenceCardDatabase>("Assets/Resources/ReferenceCards/_ReferenceCardDatabase.asset");

        Assert.That(database.Curses, Has.None.Null);
        Assert.That(database.Rules, Has.None.Null);
        Assert.That(database.Curses.Distinct().Count(), Is.EqualTo(AssetDatabase.FindAssets("t:CurseCardData").Length));
        Assert.That(database.Rules.Distinct().Count(), Is.EqualTo(AssetDatabase.FindAssets("t:RuleCardData").Length));
        Assert.That(database.Curses.Select(curse => curse.description), Is.Unique);
        Assert.That(database.Curses.Select(curse => curse.copies), Has.All.Positive);
        Assert.That(database.Curses.Select(curse => curse.stars), Has.All.Positive);
        Assert.That(database.Rules.Select(rule => rule.description), Has.None.Empty);
    }
}
