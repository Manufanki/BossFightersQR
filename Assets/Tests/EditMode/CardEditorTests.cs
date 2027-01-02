using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Own cards: their building blocks, their text and their files.
public class CardEditorTests
{
    private static CardData[] GameCardAssets => Resources.LoadAll<CardData>("Cards");

    private string _folder;

    [SetUp]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"CardEditorTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void RemoveFolder() => Directory.Delete(_folder, true);

    private CardStore Open() => new CardStore(_folder);

    private static CardData Create(params CardEffect[] effects)
    {
        var card = ScriptableObject.CreateInstance<CardData>();
        card.cardName = "Glutklinge";
        card.lootStars = 3;
        card.effects.AddRange(effects);
        return card;
    }

    [Test]
    public void EveryEffectHasABlockAndASentence()
    {
        IEnumerable<Type> kinds = typeof(CardEffect).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(CardEffect)) && !type.IsAbstract);
        Assert.That(kinds.Where(type => BossBlocks.Find(type) == null), Is.Empty, "Add a line to CardBlocks.");
        foreach (BossBlock block in BossBlocks.Kinds(typeof(CardEffect)))
        {
            object part = block.Create();
            Assert.That(CardWords.Describe((CardEffect)part), Does.Not.Contain("{").And.Not.Contain("["), block.Id);
            // Everything that is no part of the sentence needs a name of its own.
            foreach (FieldInfo field in block.Extras)
                Assert.That(BossWords.HasLabel(field), $"{block.Id}: {field.Name}");
            foreach (FieldInfo field in BossFormat.GetFields(block.Type).Where(field => field.FieldType.IsEnum))
                Assert.That(Enum.GetValues(field.FieldType).Cast<Enum>().Count(choice => BossWords.HasName(choice) && CardBlocks.IsAllowed(part, choice)), Is.GreaterThan(1), $"{block.Id}: {field.Name}");
        }
    }

    [Test]
    public void EveryCardOfTheGameSurvivesTheFormatAndHasAText()
    {
        foreach (CardData card in GameCardAssets)
        {
            var copy = ScriptableObject.CreateInstance<CardData>();
            BossFormat.Read(BossFormat.Write(card), copy);
            copy.name = card.name;
            copy.picture = card.picture;
            Assert.That(JsonUtility.ToJson(copy), Is.EqualTo(JsonUtility.ToJson(card)), card.name);
            Assert.That(CardWords.Describe(card), Is.Not.Empty, card.name);
        }
    }

    [Test]
    public void TheTextFollowsTheEffects()
    {
        CardData card = Create(
            new AttackCardEffect { damageType = DamageType.Poison, damage = new EffectValue { constant = 2 } },
            new HealCardEffect { healing = new EffectValue { constant = -2 }, targetMode = TargetMode.ActivePlayer },
            new NextCardCardEffect { kind = CardKind.Attack, damageType = DamageType.Magic, bonus = 3 },
            new ProtectionCardEffect { protection = new EffectValue { mode = EffectValue.Mode.CurrentRound }, targetMode = TargetMode.OnePlayer });
        card.leavesFight = true;
        Assert.That(CardWords.Describe(card).Split('\n'), Is.EqualTo(new[]
        {
            "Der Boss erhält 2 Gift.",
            "Du verlierst 2 Leben.",
            "Nächste Karte mit einem Angriff (Magie) wird um 3 stärker.",
            "Schutz (Nummer der Runde).",
            "Entferne diese Karte für den restlichen Bosskampf aus dem Spiel."
        }));
    }

    [Test]
    public void CardsAreStillThereNextTime()
    {
        CustomCard card = Open().Add(Create(new ShieldStrikeCardEffect { damage = new EffectValue { constant = 4 } }), new BossPicture { template = "Pyrofalle" });
        CustomCard loaded = Open().Cards.Single();
        Assert.That((loaded.Id, loaded.Data.name, loaded.Data.lootStars, loaded.Picture.template), Is.EqualTo((card.Id, card.Data.name, 3, "Pyrofalle")));
        Assert.That(loaded.Data.description, Is.EqualTo("Senke einen Boss-Schild deiner Wahl um 4."));
        Assert.That(Open().Find(card.Data), Is.Not.Null);
    }

    [Test]
    public void AnOwnTextStays()
    {
        CardData data = Create(new LightningCardEffect { additionalActions = 1 });
        data.description = "Los!";
        CustomCard card = Open().Add(data, hasOwnText: true);
        data.effects.Clear();
        Assert.That((card.Write(), Open().Cards.Single().Data.description), Is.EqualTo((card.Write(), "Los!")));
    }

    [Test]
    public void ACopyKeepsItsPictureWhenTheOriginalIsDeleted()
    {
        CardStore store = Open();
        CustomCard card = store.Add(Create(new TakeTokenCardEffect()));
        card.Picture = new BossPicture { file = store.AddPicture(card, new byte[] { 1, 2, 3 }) };
        CustomCard copy = store.Copy(card);
        store.Delete(card);
        Assert.That(Open().Cards.Single().Data.cardName, Is.EqualTo("Glutklinge (Kopie)"));
        Assert.That(store.ReadPicture(copy.Picture.file), Is.EqualTo(new byte[] { 1, 2, 3 }));
    }

    [Test]
    public void ABrokenFileHidesOnlyItself()
    {
        Open().Add(Create(new TakeTokenCardEffect()));
        File.WriteAllText(Path.Combine(_folder, "broken.json"), "{}");
        CardStore store = Open();
        Assert.That((store.Cards.Count(), store.Unreadable), Is.EqualTo((1, 1)));
    }

    [Test]
    public void EveryCardHasItsOwnCodeThatStays()
    {
        CardStore store = Open();
        CustomCard card = store.Add(CardStore.Copy(GameCardAssets[0]));
        CustomCard copy = store.Copy(card);
        Assert.That(card.Data.qrId, Is.EqualTo(card.Code).And.Length.EqualTo(8).And.Not.EndsWith("="));
        Assert.That(copy.Data.qrId, Is.Not.EqualTo(card.Data.qrId));
        Assert.That(Open().Find(card.Data).Data.qrId, Is.EqualTo(card.Code));
        Assert.That(GameCardAssets.All(other => other.qrId.Length == 0 || other.qrId.EndsWith("==")), Is.True);
    }

    [Test]
    public void TheCameraReadsThePrintedCode()
    {
        const int Size = 400;
        CustomCard card = Open().Add(Create(new TakeTokenCardEffect()));
        ZXing.Common.BitMatrix code = CardPdf.Encode(card.Code);
        Assert.That(code.Width, Is.EqualTo(21), "As small as on the other cards.");
        // White on black and on its corner, as on the back of the card.
        var pixels = new Color32[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = i % Size - Size / 2f, y = i / Size - Size / 2f;
            int column = Mathf.FloorToInt((x + y) * 0.0884f + 10.5f), row = Mathf.FloorToInt((y - x) * 0.0884f + 10.5f);
            bool isWhite = column >= 0 && row >= 0 && column < 21 && row < 21 && code[column, row];
            pixels[i] = isWhite ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
        }
        var decoder = new QrDecoder();
        string Read() => decoder.Decode(pixels, Size, Size);
        // The reader looks for white codes on every third attempt.
        Assert.That(Read() ?? Read() ?? Read(), Is.EqualTo(card.Code));
    }

    [TestCase("Glut & Asche (Kopie)", "Glut-Asche-Kopie")]
    [TestCase("Ätherklinge", "Ätherklinge")]
    [TestCase("../..", "Karte")]
    public void FileNamesAreAllowedEverywhere(string name, string expected) => Assert.That(FileSaver.Clean(name), Is.EqualTo(expected));

    [Test]
    public void MistakesAreFound()
    {
        Assert.That(CardCheck.Run(Create(new LightningCardEffect { additionalActions = 1 })), Is.Empty);
        Assert.That(CardCheck.Run(Create()).Count, Is.EqualTo(1));
        Assert.That(CardCheck.Run(Create(new NextCardCardEffect { kind = CardKind.Attack })).Count, Is.EqualTo(1));
        Assert.That(CardCheck.Run(Create(new SpecialCardEffect { description = " " })).Count, Is.EqualTo(1));
        Assert.That(CardCheck.Run(Create(new TakeTokenCardEffect(), new ConditionCardEffect { minimum = 10 })).Count, Is.EqualTo(1));
        foreach (CardData card in GameCardAssets)
            Assert.That(CardCheck.Run(card), Is.Empty, card.name);
    }

    [Test]
    public void RandomCardsAreReadyAndGetStrongerWithTheirStars()
    {
        var random = new SystemRandom(7);
        double Average(int stars) => Enumerable.Range(0, 200).Average(_ =>
        {
            (CardData card, string template) = CardGenerator.Create(random, stars, GameCardAssets);
            Assert.That(CardCheck.Run(card), Is.Empty);
            Assert.That((card.lootStars, card.effects.Count, template.Length > 0), Is.EqualTo((stars, 2, true)));
            return card.effects[0] is AttackCardEffect attack ? attack.damage.constant : 0;
        });
        Assert.That(Average(10), Is.GreaterThan(Average(1)));
    }

    [Test]
    public void RandomItemsAreReadyToUse()
    {
        var random = new SystemRandom(7);
        for (int i = 0; i < 100; i++)
        {
            (CardData item, string template) = CardGenerator.CreateItem(random, GameCardAssets);
            Assert.That(CardCheck.Run(item), Is.Empty);
            Assert.That((item.isItem, item.lootStars, template.Length > 0), Is.EqualTo((true, 0, true)), item.cardName);
        }
        Assert.That(CardCheck.Run(MyCardsScreen.CreateEmptyItem()), Is.Empty);
    }
}
