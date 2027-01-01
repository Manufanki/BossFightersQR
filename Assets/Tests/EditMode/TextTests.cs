using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

[SetUpFixture]
public class GermanEditModeTests
{
    private GermanTexts _german;

    [OneTimeSetUp]
    public void SetUp() => _german = new GermanTexts();

    [OneTimeTearDown]
    public void TearDown() => _german.Dispose();
}

// The texts of the game in other languages.
public class TextTests
{
    [TearDown]
    public void BackToGerman() => Texts.Use(Language.German);

    private static void UseEnglish() => Texts.Use(Language.English, GameLanguage.Load("Texts/en"));

    private static CampaignLibrary Library =>
        AssetDatabase.LoadAssetAtPath<CampaignLibrary>("Assets/Resources/Campaigns/_CampaignLibrary.asset");

    // After new or changed texts: "BossFightersQR > Texte einsammeln", then translate what is missing.
    [Test]
    public void EveryTextIsTranslatedToEnglish()
    {
        PoFile english = GameLanguage.Load("Texts/en");
        Assert.That(english, Is.Not.Null, "Unity did not import the translation with the PoImporter.");
        Assert.That(TextMenu.Collect().FindProblems(english), Is.Empty);
    }

    [Test]
    public void TheCollectorFindsTextsInCode()
    {
        const string Code = @"
            // Texts.Get(""im Kommentar"")
            Show(Texts.Get(""Ein \""Text\""""), ""ohne Aufruf"");
            Show(Texts.Format($""{player.Name} verliert {Get(amount):F0} Leben.""));
            Show(Texts.Count(cards, ""{0} Karte"", ""{0} Karten""));";
        Assert.That(SourceTexts.Find(Code).Select(entry => entry.Text),
            Is.EqualTo(new[] { "Ein \"Text\"", "{0} verliert {1:F0} Leben.", "{0} Karte" }));
        Assert.That(SourceTexts.Find(Code).Last().Plural, Is.EqualTo("{0} Karten"));
    }

    [Test]
    public void APoFileSurvivesSavingAndReading()
    {
        var file = new PoFile("Language: en\n");
        file.Add(new PoEntry { Text = "Zeile 1\nZeile \"2\"\\", Translations = new[] { "Line 1\nLine \"2\"\\" } });
        file.Add(new PoEntry { Context = "Marker", Text = "Gift", Translations = new[] { "poison" }, NeedsReview = true });
        file.Add(new PoEntry { Text = "{0} Karte", Plural = "{0} Karten", Translations = new[] { "{0} card", "{0} cards" } });

        PoFile read = PoFile.Read(file.Write());

        Assert.That(read.Write(), Is.EqualTo(file.Write()));
        Assert.That(read.Find(null, "Zeile 1\nZeile \"2\"\\"), Is.EqualTo("Line 1\nLine \"2\"\\"));
        Assert.That(read.FindPlural("{0} Karte", 1), Is.EqualTo("{0} card"));
        Assert.That(read.FindPlural("{0} Karte", 0), Is.EqualTo("{0} cards"));
        Assert.That(read.FindEntry(PoEntry.GetKey("Marker", "Gift")).NeedsReview, Is.True);
    }

    [Test]
    public void WithoutATranslationTheTextStaysGerman()
    {
        Texts.Use(Language.English, new PoFile());
        int amount = 2;
        Assert.That(Texts.Get("Karten"), Is.EqualTo("Karten"));
        Assert.That(Texts.Format($"{amount} Leben"), Is.EqualTo("2 Leben"));
        Assert.That(Texts.Count(1, "{0} Karte", "{0} Karten"), Is.EqualTo("1 Karte"));
    }

    [Test]
    public void NumbersFollowTheLanguage()
    {
        Assert.That(GameText.GetNumber(1.5m), Is.EqualTo("1,5"));
        UseEnglish();
        Assert.That(GameText.GetNumber(1.5m), Is.EqualTo("1.5"));
        Assert.That(GameText.GetNumber(2m), Is.EqualTo("2"));
    }

    [Test]
    public void EnglishBossesAreCompleteCopies()
    {
        CampaignLibrary original = Library;
        string before = string.Join("\n", GetBosses(original).SelectMany(BossTexts.GetAll));
        UseEnglish();
        CampaignLibrary english = TranslatedCampaigns.Get(original);

        Assert.That(TranslatedCampaigns.Get(original), Is.SameAs(english));
        Assert.That(GetBosses(english).Select(boss => boss.name), Is.EqualTo(GetBosses(original).Select(boss => boss.name)));
        foreach ((BossData translated, BossData german) in GetBosses(english).Zip(GetBosses(original), (one, other) => (one, other)))
        {
            Assert.That(translated, Is.Not.SameAs(german));
            Assert.That(translated.FindProblems(), Is.Empty, translated.name);
            Assert.That(translated.abilities, Is.Not.EqualTo(german.abilities), translated.name);
        }
        Assert.That(string.Join("\n", GetBosses(original).SelectMany(BossTexts.GetAll)), Is.EqualTo(before), "The assets were changed.");
    }

    [Test]
    public void GeneratedCardTextsAreEnglish()
    {
        UseEnglish();
        Assert.That(CardWords.Describe(new AttackCardEffect { damageType = DamageType.Melee, damage = Fixed(3) }), Is.EqualTo("Melee attack 3."));
        Assert.That(CardWords.Describe(new HealCardEffect { healing = Fixed(2), targetMode = TargetMode.AllPlayers }), Is.EqualTo("All heroes each regain 2 health."));
        Assert.That(CardWords.Describe(new DrawCardEffect { cardsToDraw = Fixed(1), targetMode = TargetMode.OnePlayer }), Is.EqualTo("A hero of your choice draws 1 card."));
        Assert.That(CardWords.Describe(new DrawCardEffect { cardsToDraw = Fixed(-2), targetMode = TargetMode.ActivePlayer }), Is.EqualTo("You put 2 hand cards onto the draw pile."));
    }

    private static EffectValue Fixed(int number) => new EffectValue { constant = number };

    private static List<BossData> GetBosses(CampaignLibrary library) =>
        library.campaigns.SelectMany(campaign => campaign.bosses).Select(entry => entry.boss).Where(boss => boss != null).ToList();
}
