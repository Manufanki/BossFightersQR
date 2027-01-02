using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

// How a boss does against groups of one rank.
public enum BossVerdict { Hopeless, VeryHard, Challenging, Doable, TooEasy }

public sealed class RankResult
{
    public int Rank { get; }
    public int Fights { get; private set; }
    public int Wins { get; private set; }
    public float AverageRounds => Fights > 0 ? _rounds / (float)Fights : 0;
    public float WinRate => Fights > 0 ? Wins / (float)Fights : 0;

    // How far the true rate may be off, up or down, in 19 of 20 cases (Wilson score).
    public float Margin
    {
        get
        {
            const float z = 1.96f;
            return Fights == 0 ? 1 : z / (1 + z * z / Fights) * (float)Math.Sqrt(WinRate * (1 - WinRate) / Fights + z * z / (4f * Fights * Fights));
        }
    }

    public BossVerdict Verdict => WinRate < 0.05f ? BossVerdict.Hopeless
        : WinRate < 0.3f ? BossVerdict.VeryHard
        : WinRate < 0.6f ? BossVerdict.Challenging
        : WinRate < 0.9f ? BossVerdict.Doable
        : BossVerdict.TooEasy;

    private long _rounds;

    public RankResult(int rank) => Rank = rank;

    public void Add(SimulationResult result)
    {
        Fights++;
        Wins += result.IsVictory ? 1 : 0;
        _rounds += result.Rounds;
    }
}

// Which boss is tested against whom.
public sealed class AnalysisSetup
{
    public BossData Boss;
    public Difficulty Difficulty = Difficulty.Advanced;
    public HeroTactic Tactic = HeroTactic.Balanced;

    // The heroes of a group, or null for any groups of this size.
    public (HeroType Hero, ClassType Class)[] Party;
    public int Heroes = 2;

    // The same for every rank. Null: each rank has its own.
    public IReadOnlyCollection<CardData> Items;

    public AnalysisSetup With(BossData boss) =>
        new AnalysisSetup { Boss = boss, Difficulty = Difficulty, Tactic = Tactic, Party = Party, Heroes = Heroes, Items = Items };
}

// Tests in a few seconds whether a boss can be defeated, for every rank a group can have. Works
// for every boss that can be fought, also for one nobody has ever played. The results are usable
// early and get better the longer it runs, so a screen can show them while it continues.
public sealed class BossAnalysis
{
    public const int MostFights = 100;
    private const int FirstFights = 20;

    private static readonly HeroType[] Heroes = { HeroType.Dwarf, HeroType.Elf, HeroType.Troll, HeroType.Halfing };
    private static readonly ClassType[] Classes = { ClassType.Warrior, ClassType.Mage, ClassType.Rogue, ClassType.Druid };

    private readonly SimulationCards _cards;
    private readonly AnalysisSetup _setup;
    private readonly int _seed;
    private readonly RankResult[] _ranks;
    private int _next;
    private int _pass;

    public IReadOnlyList<RankResult> Ranks => _ranks;
    public bool IsComplete => _pass >= MostFights;
    public int Fights => _ranks.Sum(rank => rank.Fights);

    // The lowest rank that wins at least every second fight, or null.
    public int? EasiestStart
    {
        get
        {
            foreach (RankResult rank in _ranks)
                if (rank.WinRate >= 0.5f)
                    return rank.Rank;
            return null;
        }
    }

    public BossAnalysis(SimulationCards cards, AnalysisSetup setup, int seed = 1)
    {
        if (setup.Boss.attacks.Count == 0)
            throw new ArgumentException("A boss without attacks cannot be tested.", nameof(setup));

        _cards = cards;
        _setup = setup;
        _seed = seed;
        _ranks = Enumerable.Range(0, HeroGroup.MaxRank + 1).Select(rank => new RankResult(rank)).ToArray();
    }

    // Continues for about this long. The ranks take turns, so all of them are equally precise.
    public void Run(float seconds)
    {
        var watch = Stopwatch.StartNew();
        while (!IsComplete && watch.Elapsed.TotalSeconds < seconds)
            PlayNext();
    }

    public void PlayNext()
    {
        if (IsComplete)
            return;

        RankResult rank = _ranks[_next];
        if (!IsDecided(rank))
            rank.Add(Play(_cards, _setup, rank.Rank, _pass, _seed));
        if (++_next == _ranks.Length)
        {
            _next = 0;
            _pass++;
        }
    }

    // Further fights would not change the verdict.
    private static bool IsDecided(RankResult rank) => rank.Fights >= FirstFights && (rank.Wins == 0 || rank.Wins == rank.Fights);

    // Every rank meets the same luck, so a difference between two ranks comes from the cards.
    public static SimulationResult Play(SimulationCards cards, AnalysisSetup setup, int rank, int fight, int firstSeed)
    {
        int seed = unchecked(firstSeed * 7919 + fight * 104729);
        return new SimulatedBattle(cards, new SimulationSetup
        {
            Boss = setup.Boss,
            Difficulty = setup.Difficulty,
            Tactic = setup.Tactic,
            Party = setup.Party ?? DrawParty(setup.Heroes, new SystemRandom(seed)),
            Rank = rank,
            Items = setup.Items
        }, seed).Play();
    }

    // The box has every hero and every class once.
    private static (HeroType, ClassType)[] DrawParty(int size, IRandom random)
    {
        var heroes = Heroes.ToList();
        var classes = Classes.ToList();
        T Take<T>(List<T> items)
        {
            int index = random.Range(0, items.Count);
            T item = items[index];
            items.RemoveAt(index);
            return item;
        }
        return Enumerable.Range(0, Math.Min(size, Heroes.Length)).Select(_ => (Take(heroes), Take(classes))).ToArray();
    }
}
