using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Cards and bosses store their effects via [SerializeReference], including the assembly name.
// These tests compare every asset with a snapshot taken from the YAML before the assemblies
// were split, so a moved or renamed type can never silently drop effects.
public class AssetIntegrityTests
{
    private const string SnapshotPath = "Assets/Tests/EditMode/AssetEffectSnapshot.txt";

    private static Dictionary<string, string> LoadSnapshot() =>
        File.ReadAllLines(SnapshotPath)
            .Where(line => line.Length > 0)
            .Select(line => line.Split('|'))
            .ToDictionary(parts => parts[0], parts => parts[1]);

    private static string Describe(IEnumerable<object> items) =>
        string.Join(",", items.Select(item => item == null ? "MISSING" : item.GetType().Name));

    [Test]
    public void EveryCardLoadsTheSameEffectsAsBefore()
    {
        Dictionary<string, string> expected = LoadSnapshot();
        string[] paths = AssetDatabase.FindAssets("t:CardData").Select(AssetDatabase.GUIDToAssetPath).ToArray();

        Assert.That(paths, Is.EquivalentTo(expected.Keys.Where(path => path.Contains("/Cards/"))));
        foreach (string path in paths)
        {
            CardData card = AssetDatabase.LoadAssetAtPath<CardData>(path);
            Assert.That(Describe(card.effects), Is.EqualTo(expected[path]), path);
            Assert.That(SerializationUtility.HasManagedReferencesWithMissingTypes(card), Is.False, path);
        }
    }

    [Test]
    public void EveryBossLoadsTheSameTriggersAsBefore()
    {
        foreach (KeyValuePair<string, string> entry in LoadSnapshot().Where(e => e.Key.Contains("/Bosses/")))
        {
            BossData boss = AssetDatabase.LoadAssetAtPath<BossData>(entry.Key);
            string actual = string.Join(",", boss.modularTriggers.Select(trigger =>
                trigger == null ? "MISSING" : $"{trigger.GetType().Name}({Describe(trigger.effects).Replace(',', '+')})"));

            Assert.That(actual, Is.EqualTo(entry.Value), entry.Key);
            Assert.That(SerializationUtility.HasManagedReferencesWithMissingTypes(boss), Is.False, entry.Key);
        }
    }

    [Test]
    public void DatabaseContainsEveryCardExactlyOnce()
    {
        CardDatabase database = AssetDatabase.LoadAssetAtPath<CardDatabase>("Assets/Resources/Cards/_CardDatabase.asset");
        int assetCount = AssetDatabase.FindAssets("t:CardData").Length;

        Assert.That(database.Cards, Has.None.Null);
        Assert.That(database.Cards.Distinct().Count(), Is.EqualTo(database.Cards.Count));
        Assert.That(database.Cards.Count, Is.EqualTo(assetCount));
    }
    [Test]
    public void EveryCardHasItsTextAndItsOwnQrCode()
    {
        CardDatabase database = AssetDatabase.LoadAssetAtPath<CardDatabase>("Assets/Resources/Cards/_CardDatabase.asset");

        foreach (CardData card in database.Cards)
        {
            Assert.That(card.description, Is.Not.Null.And.Not.Empty, card.cardName);
            Assert.That(card.effects, Is.Not.Empty, card.cardName);
        }
        Assert.That(database.Cards.Select(card => card.qrId), Is.Unique);
    }
}
