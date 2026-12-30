using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Everything the simulation needs from the project.
public sealed class Library
{
    public IReadOnlyList<BossData> Bosses { get; }
    public IReadOnlyList<CardData> Cards { get; }
    public IReadOnlyList<CurseCardData> Curses { get; }
    public IReadOnlyList<HeroCardData> HeroCards { get; }

    // Loot[n] are the cards with n stars.
    public IReadOnlyDictionary<int, CardData[]> Loot { get; }
    public CardData Slime { get; }

    // Uses up an action if a hero can do nothing else.
    public CardData Pass { get; }

    private readonly Dictionary<string, CardData> _items = new Dictionary<string, CardData>();

    public Library(string project)
    {
        string resources = Path.Combine(project, "Assets", "Resources");
        List<T> LoadAll<T>(string folder) where T : UnityEngine.ScriptableObject, new() =>
            Directory.GetFiles(Path.Combine(resources, folder), "*.asset", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal).Where(AssetLoader.IsAsset<T>).Select(AssetLoader.Load<T>).ToList();

        Bosses = LoadAll<BossData>("Bosses").Where(boss => boss.attacks.Count > 0 && boss.name != "NewBoss").ToList();
        HeroCards = LoadAll<HeroCardData>("HeroCards");
        Curses = LoadAll<CurseCardData>("ReferenceCards");

        List<CardData> cards = LoadAll<CardData>("Cards");
        Pass = new CardData { name = "Passen", cardName = "Passen", qrId = "simulator-pass", isItem = true };
        Pass.effects.Add(new TableSpecialCardEffect { description = "Passen" });
        cards.Add(Pass);
        Cards = cards;

        Slime = cards.Single(card => card.name == "Schleim");
        foreach (CardData item in cards.Where(card => card.isItem))
            _items[item.name] = item;

        Loot = Directory.GetDirectories(Path.Combine(resources, "Cards"), "Loot *").ToDictionary(
            folder => int.Parse(Path.GetFileName(folder).Substring(5)),
            folder =>
            {
                var names = Directory.GetFiles(folder, "*.asset").Select(Path.GetFileNameWithoutExtension).ToHashSet();
                return cards.Where(card => !card.isItem && names.Contains(card.name) && card.heroType == HeroType.All && card.classType == ClassType.All).ToArray();
            });
    }

    public CardData Item(string name) => _items[name];

    // The best cards a group has that defeated every boss before this one.
    public HeroCardData GetCard(HeroType hero, int groupRank) =>
        HeroCards.Where(card => card.heroType == hero && card.stars <= groupRank).MaxBy(card => card.stars);
    public HeroCardData GetCard(ClassType heroClass, int groupRank) =>
        HeroCards.Where(card => card.classType == heroClass && card.stars <= groupRank).MaxBy(card => card.stars);
}
