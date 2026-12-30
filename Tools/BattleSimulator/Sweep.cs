using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// Plays every combination of boss, difficulty, group and tactic many times.
public static class Sweep
{
    private sealed class Tally
    {
        public int Fights;
        public int Wins;
        public long Rounds;
        public double BossLeft;
        public double HeroLeft;
    }

    public static void Run(SimulationCards library, BossData[] bosses, List<(HeroType, ClassType)[]> parties, int fights, int seed, string folder, string lootFile)
    {
        var setups = (from boss in bosses
                      from difficulty in Enum.GetValues<Difficulty>()
                      from party in parties
                      from tactic in HeroTactic.All
                      select new SimulationSetup { Boss = boss, Difficulty = difficulty, Party = party, Tactic = tactic }).ToArray();
        LootAdvice advice = lootFile != null ? new LootAdvice(library, lootFile) : null;

        var rows = new string[setups.Length];
        var loot = new ConcurrentDictionary<(string Boss, Difficulty Difficulty, int Players, string Tactic, string Card), int[]>();
        var watch = Stopwatch.StartNew();
        int done = 0;
        Parallel.For(0, setups.Length, i =>
        {
            SimulationSetup setup = setups[i];
            var tally = new Tally();
            var cards = new Dictionary<string, int[]>();
            for (int fight = 0; fight < fights; fight++)
            {
                // The same seed for the same fight, whatever else is simulated.
                int fightSeed = HashSeed(seed, setup, fight);
                SimulationSetup played = advice == null ? setup : new SimulationSetup
                {
                    Boss = setup.Boss, Difficulty = setup.Difficulty, Party = setup.Party, Tactic = setup.Tactic,
                    Loot = advice.Choose(setup, new SystemRandom(fightSeed ^ 0x5bd1e995))
                };
                SimulationResult result = new SimulatedBattle(library, played, fightSeed).Play();
                tally.Fights++;
                tally.Rounds += result.Rounds;
                tally.HeroLeft += result.HeroHealthLeft;
                tally.BossLeft += result.BossHealthLeft;
                if (result.IsVictory)
                    tally.Wins++;
                foreach (CardData card in result.Loot.SelectMany(hero => hero))
                {
                    if (!cards.TryGetValue(card.name, out int[] count))
                        cards[card.name] = count = new int[2];
                    count[0]++;
                    count[1] += result.IsVictory ? 1 : 0;
                }
            }

            foreach ((string card, int[] count) in cards)
            {
                int[] sum = loot.GetOrAdd((setup.Boss.name, setup.Difficulty, setup.Party.Length, setup.Tactic.Name, card), _ => new int[2]);
                Interlocked.Add(ref sum[0], count[0]);
                Interlocked.Add(ref sum[1], count[1]);
            }
            rows[i] = string.Join(";", setup.Boss.rank, setup.Boss.bossName, setup.Difficulty, setup.Party.Length,
                string.Join(" + ", setup.Party.Select(member => GameText.GetName(member.Hero, member.Class))), setup.Tactic.Name,
                tally.Fights, tally.Wins, (tally.Rounds / (double)fights).ToString("F2"), (tally.BossLeft / fights).ToString("F3"), (tally.HeroLeft / fights).ToString("F3"));
            int count2 = Interlocked.Increment(ref done);
            if (count2 % 1000 == 0)
                Console.WriteLine($"{count2}/{setups.Length} combinations, {watch.Elapsed:hh\\:mm\\:ss}");
        });

        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "combinations.csv"),
            rows.Prepend("rank;boss;difficulty;players;party;tactic;fights;wins;rounds;bossLeft;heroLeft"));
        File.WriteAllLines(Path.Combine(folder, "loot.csv"), loot.OrderBy(entry => entry.Key.ToString(), StringComparer.Ordinal)
            .Select(entry => string.Join(";", entry.Key.Boss, entry.Key.Difficulty, entry.Key.Players, entry.Key.Tactic, entry.Key.Card, entry.Value[0], entry.Value[1]))
            .Prepend("boss;difficulty;players;tactic;card;fights;wins"));
        Console.WriteLine($"{setups.Length} combinations, {setups.Length * (long)fights} fights in {watch.Elapsed:hh\\:mm\\:ss}");
    }

    private static int HashSeed(int seed, SimulationSetup setup, int fight)
    {
        unchecked
        {
            int hash = seed;
            void Add(int value) => hash = (hash ^ value) * 16777619 + 374761393;
            Add(setup.Boss.rank);
            Add((int)setup.Difficulty);
            foreach ((HeroType hero, ClassType heroClass) in setup.Party)
                Add((int)hero * 8 + (int)heroClass);
            // Not the tactic: every tactic meets the same decks and the same luck at the start.
            Add(fight);
            return hash;
        }
    }
}

// Loot chosen by experience: what won most often in an earlier run with random loot.
public sealed class LootAdvice
{
    private readonly SimulationCards _library;
    private readonly Dictionary<(string, string, string), double> _wins = new Dictionary<(string, string, string), double>();

    public LootAdvice(SimulationCards library, string file)
    {
        _library = library;
        foreach (var group in File.ReadLines(file).Skip(1).Select(line => line.Split(';')).GroupBy(row => (row[0], row[3], row[4])))
            _wins[group.Key] = group.Sum(row => double.Parse(row[6])) / group.Sum(row => double.Parse(row[5]));
    }

    // The best cards of every star go to the group; who gets which is drawn.
    public CardData[][] Choose(SimulationSetup setup, IRandom random)
    {
        int heroes = setup.Party.Length;
        var loot = Enumerable.Range(0, heroes).Select(_ => new List<CardData>()).ToArray();
        for (int stars = 1; stars < setup.Boss.rank; stars++)
        {
            List<CardData> best = _library.Loot[stars].OrderByDescending(card => _wins.GetValueOrDefault((setup.Boss.name, setup.Tactic.Name, card.name))).Take(heroes).ToList();
            foreach (List<CardData> hero in loot)
            {
                int index = random.Range(0, best.Count);
                hero.Add(best[index]);
                best.RemoveAt(index);
            }
        }
        return loot.Select(cards => cards.ToArray()).ToArray();
    }
}
