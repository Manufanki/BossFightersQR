using System;
using System.Collections.Generic;
using System.Linq;

// The cards in the box, sorted the way the simulation needs them. Can be shared by many fights.
public sealed class SimulationCards
{
    private readonly HeroCardRegistry _heroCards;
    private readonly Dictionary<string, CardData> _items;
    private readonly CardData _potion;

    public IReadOnlyList<CardData> All { get; }
    public IReadOnlyList<CurseCardData> Curses { get; }

    // Loot[n] are the cards with n stars.
    public IReadOnlyDictionary<int, CardData[]> Loot { get; }
    public CardData Slime { get; }

    // Uses up an action if a hero can do nothing else.
    public CardData Pass { get; }

    public SimulationCards(IEnumerable<CardData> cards, IEnumerable<HeroCardData> heroCards, IEnumerable<CurseCardData> curses, CardData pass)
    {
        Pass = pass;
        pass.name = pass.cardName = "Passen";
        pass.description = string.Empty;
        pass.qrId = "simulation-pass";
        pass.isItem = true;
        pass.effects = new List<CardEffect> { new SpecialCardEffect { description = "Passen" } };

        List<CardData> all = cards.Where(card => card != null).Append(pass).ToList();
        All = all;
        Curses = curses.ToList();
        _heroCards = new HeroCardRegistry(heroCards);
        Slime = all.First(card => card.name == "Schleim");
        _items = all.Where(card => card.isItem).ToDictionary(card => card.name);
        _potion = Item("Heiltrank");
        Loot = all.Where(card => card.lootStars > 0).GroupBy(card => card.lootStars).ToDictionary(group => group.Key, group => group.ToArray());
    }

    // Names of Unity assets are slow, and the heroes ask for every card they look at.
    public bool IsSlime(CardData card) => ReferenceEquals(card, Slime);
    public bool IsPotion(CardData card) => ReferenceEquals(card, _potion);

    public CardData Item(string name) => _items[name];
    public HeroCardData GetCard(HeroType hero, int groupRank) => _heroCards.GetCard(hero, groupRank);
    public HeroCardData GetCard(ClassType heroClass, int groupRank) => _heroCards.GetCard(heroClass, groupRank);
}
