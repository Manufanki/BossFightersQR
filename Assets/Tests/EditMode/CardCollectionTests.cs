using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Which printed cards the players own, and what the fight makes of their QR codes.
public class CardCollectionTests
{
    private const string Key = "CardCollectionTests";

    private static CardData[] GameCardAssets => Resources.LoadAll<CardData>("Cards");

    private string _folder;

    [SetUp]
    public void CreateFolder() => _folder = Path.Combine(Path.GetTempPath(), $"CardCollectionTests-{Guid.NewGuid():N}");

    [TearDown]
    public void RemoveFolder()
    {
        PlayerPrefs.DeleteKey(Key);
        Directory.Delete(_folder, true);
    }

    private CardCollection Open() => new CardCollection(Path.Combine(_folder, "Library"), Key);
    private CardStore OpenWorkshop() => new CardStore(Path.Combine(_folder, "Workshop"));

    private static CardData Create(string name)
    {
        var card = ScriptableObject.CreateInstance<CardData>();
        card.cardName = name;
        card.lootStars = 3;
        card.effects.Add(new AttackCardEffect { damageType = DamageType.True, damage = new EffectValue { constant = 7 } });
        return card;
    }

    [Test]
    public void AtFirstThePlayersOwnEveryCardOfTheGame()
    {
        CardData[] cards = GameCardAssets;
        Assert.That(Open().GetPlayable(cards), Is.EquivalentTo(cards));
        Assert.That(Open().GetMissing(cards), Is.Empty);

        Open().SetOwned(cards.Take(2), false);
        Open().SetOwned(cards.Take(1), true);
        Assert.That(Open().GetMissing(cards), Is.EqualTo(new[] { cards[1] }));
        Assert.That(Open().GetPlayable(cards).Count, Is.EqualTo(cards.Length - 1));
    }

    [Test]
    public void ACardOfAnotherPlayerKeepsItsCodeAndItsPicture()
    {
        CustomCard card = OpenWorkshop().Add(Create("Glutklinge"));
        card.ChangeCode();
        card.Author = "Anna";
        card.Picture = new BossPicture { file = "anna/1.jpg" };
        Open().Take(card, file => file == "anna/1.jpg" ? new byte[] { 1, 2, 3 } : null);

        CustomCard taken = Open().Taken.Single();
        Assert.That((taken.Id, taken.Code, taken.Data.qrId, taken.Author, taken.Changed), Is.EqualTo((card.Id, card.Code, card.Code, "Anna", card.Changed)));
        Assert.That(Open().ReadPicture(taken.Picture.file), Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(Open().GetPlayable(GameCardAssets).Count, Is.EqualTo(GameCardAssets.Length + 1));
        // A campaign may bring along the same card.
        Assert.That(Open().GetPlayable(new[] { card.Data }), Is.EqualTo(new[] { card.Data }));

        // A newer version replaces it.
        card.Data.cardName = "Frostklinge";
        CardCollection collection = Open();
        collection.Take(card, _ => new byte[] { 4 });
        Assert.That(Open().Taken.Single().Data.cardName, Is.EqualTo("Frostklinge"));
        collection.Drop(card.Id);
        Assert.That(Open().Taken, Is.Empty);
        Assert.That(Directory.GetFiles(Path.Combine(_folder, "Library")), Is.Empty);
    }

    [Test]
    public void TheFightKnowsActivatedCardsAndNamesTheOthers()
    {
        CustomCard card = OpenWorkshop().Add(Create("Glutklinge"));
        CardData mine = GameCardAssets.First(), missing = GameCardAssets.Last();
        CardCollection collection = Open();
        collection.Take(card, _ => null);
        collection.SetOwned(new[] { missing }, false);
        using var game = new GameFixture(playerCount: 1, collection: collection, owned: new[] { mine, missing });
        game.StartActionPhase();

        Assert.That(game.Game.UseCardByQrId(missing.qrId), Is.False);
        Assert.That(game.LastMessage, Is.EqualTo($"„{missing.Title}“ ist in eurer Kartenbibliothek nicht aktiviert."));
        game.DismissMessages();
        int health = game.Boss.CurrentHP;
        Assert.That(game.Game.UseCardByQrId(card.Code), Is.True);
        game.DismissMessages();
        Assert.That(game.Boss.CurrentHP, Is.EqualTo(health - 7));
    }

    [Test]
    public void ANewCodeSurvivesUndoingAndSaving()
    {
        CardStore store = OpenWorkshop();
        CustomCard card = store.Add(Create("Glutklinge"));
        string before = card.Write(), code = card.Code;
        store.ChangeCode(card);
        Assert.That(card.Code, Has.Length.EqualTo(8).And.Not.EqualTo(code).And.Not.EndsWith("="));
        string changed = card.Code;
        card.ReadEarlier(before);
        Assert.That((card.Code, card.Data.qrId), Is.EqualTo((changed, changed)));
        store.Save(card);
        Assert.That(OpenWorkshop().Cards.Single().Code, Is.EqualTo(changed));
        Assert.That(store.Copy(card).Code, Is.Not.EqualTo(changed));
        // The server sends it along, and another device reads the same.
        var other = new CustomCard(Guid.NewGuid().ToString("N"), ScriptableObject.CreateInstance<CardData>());
        other.Read(card.WriteForServer(new Dictionary<string, string>()));
        Assert.That(other.Data.qrId, Is.EqualTo(changed));
    }

    [Test]
    public void NobodyCanUploadTheCodeOfAGameCard()
    {
        CustomCard card = OpenWorkshop().Add(Create("Glutklinge"));
        string text = card.WriteForServer(new Dictionary<string, string>()).Replace(card.Code, GameCardAssets[0].qrId);
        Assert.That(() => card.Read(text), Throws.TypeOf<FormatException>());
    }
}
