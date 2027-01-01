using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// The quick analysis of the game for many bosses at once, repeated for more precise numbers.
public static class RankTable
{
    public static void Run(SimulationCards cards, BossData[] bosses, HeroTactic tactic, int repeats, int seed, string folder)
    {
        var setups = (from boss in bosses
                      from difficulty in Enum.GetValues<Difficulty>()
                      from heroes in new[] { 2, 3, 4 }
                      select new AnalysisSetup { Boss = boss, Difficulty = difficulty, Heroes = heroes, Tactic = tactic }).ToArray();
        var rows = new IEnumerable<string>[setups.Length];
        Parallel.For(0, setups.Length, i =>
        {
            AnalysisSetup setup = setups[i];
            BossAnalysis[] runs = Enumerable.Range(seed, repeats).Select(run => new BossAnalysis(cards, setup, run)).ToArray();
            foreach (BossAnalysis run in runs)
                run.Run(float.MaxValue);
            rows[i] = Enumerable.Range(0, HeroGroup.MaxRank + 1).Select(rank => string.Join(";", setup.Boss.rank, setup.Boss.bossName, setup.Difficulty, setup.Heroes, rank,
                runs.Sum(run => run.Ranks[rank].Fights), runs.Sum(run => run.Ranks[rank].Wins), (runs.Sum(run => run.Ranks[rank].AverageRounds * run.Ranks[rank].Fights) / runs.Sum(run => run.Ranks[rank].Fights)).ToString("F2"))).ToArray();
        });
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "ranks.csv"), rows.SelectMany(lines => lines).Prepend("boss;name;difficulty;players;rank;fights;wins;rounds"));
    }
}
