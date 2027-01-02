using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;

// How often two heroes win a stage with the rank and the loot they have by then. Works in small
// pieces, so the menu stays alive.
public sealed class StageAnalysis
{
    public const int MostFights = 60;
    public const int FirstFights = 15;

    private static readonly HeroType[] Heroes = { HeroType.Dwarf, HeroType.Elf, HeroType.Troll, HeroType.Halfing };
    private static readonly ClassType[] Classes = { ClassType.Warrior, ClassType.Mage, ClassType.Rogue, ClassType.Druid };

    private readonly SimulationCards _cards;
    private readonly BossData _boss;
    private readonly int _rank;
    private readonly int _cardsPerHero;
    private readonly List<CardData[]> _chests;
    private readonly List<CardData> _items;
    private int _wins;
    private int _rounds;

    public int Fights { get; private set; }
    public bool IsComplete => Fights >= MostFights;
    public float WinRate => Fights > 0 ? _wins / (float)Fights : 0;
    public float AverageRounds => Fights > 0 ? _rounds / (float)Fights : 0;

    // The boss of the stage must be ready to fight.
    public StageAnalysis(SimulationCards cards, CampaignContent content, int stage)
    {
        _cards = cards;
        _boss = content.FindBoss(content.Plan.stages[stage]);
        _rank = content.GetRank(stage);
        _cardsPerHero = content.Plan.cardsPerHero;
        _chests = content.Plan.stages.Take(stage).Select(before => content.GetLoot(before).Where(card => !card.isItem && CardCheck.Run(card).Count == 0).ToArray()).ToList();
        _items = content.GetItems(content.Plan.stages.Take(stage), _rank).Where(card => CardCheck.Run(card).Count == 0).ToList();
    }

    public void Run(float seconds)
    {
        var watch = Stopwatch.StartNew();
        while (!IsComplete && watch.Elapsed.TotalSeconds < seconds)
            PlayNext();
    }

    private void PlayNext()
    {
        int seed = unchecked(7919 + Fights * 104729);
        var random = new SystemRandom(seed);
        (HeroType, ClassType)[] party = Draw(Heroes, 2, random).Zip(Draw(Classes, 2, random), (hero, heroClass) => (hero, heroClass)).ToArray();
        var battle = new SimulatedBattle(_cards, new SimulationSetup { Boss = _boss, Difficulty = Difficulty.Advanced, Party = party, Rank = _rank, Loot = DrawLoot(party.Length, random), Items = _items }, seed);
        SimulationResult result = battle.Play();
        _wins += result.IsVictory ? 1 : 0;
        _rounds += result.Rounds;
        Fights++;
    }

    // Every chest as the heroes would share it out. A new card takes the place of one with the same stars.
    private CardData[][] DrawLoot(int heroes, IRandom random)
    {
        var decks = Enumerable.Range(0, heroes).Select(_ => new Dictionary<int, CardData>()).ToArray();
        foreach (CardData[] chest in _chests)
        {
            CardData[] cards = Draw(chest, chest.Length, random);
            for (int i = 0; i < cards.Length && i < heroes * _cardsPerHero; i++)
                decks[i % heroes][cards[i].lootStars] = cards[i];
        }
        return decks.Select(deck => deck.Values.ToArray()).ToArray();
    }

    private static T[] Draw<T>(IEnumerable<T> all, int count, IRandom random)
    {
        List<T> left = all.ToList();
        var drawn = new List<T>();
        while (drawn.Count < count && left.Count > 0)
        {
            int index = random.Range(0, left.Count);
            drawn.Add(left[index]);
            left.RemoveAt(index);
        }
        return drawn.ToArray();
    }
}
