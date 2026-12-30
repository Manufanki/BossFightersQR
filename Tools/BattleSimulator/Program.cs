using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public static class Program
{
    private static readonly HeroType[] Heroes = { HeroType.Dwarf, HeroType.Elf, HeroType.Troll, HeroType.Halfing };
    private static readonly ClassType[] Classes = { ClassType.Warrior, ClassType.Mage, ClassType.Rogue, ClassType.Druid };

    public static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string Option(string name, string fallback)
        {
            int index = Array.IndexOf(args, "--" + name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        var library = new Library(Option("project", null) ?? FindProject());
        BossData[] bosses = Option("boss", null) is string chosen
            ? chosen.Split(',').Select(name => library.Bosses.Single(boss => boss.rank.ToString() == name || boss.name == name)).ToArray()
            : library.Bosses.ToArray();
        int fights = int.Parse(Option("fights", "100"));
        int seed = int.Parse(Option("seed", "1"));

        switch (args.FirstOrDefault())
        {
            case "sweep":
                Sweep.Run(library, bosses, AllParties(), fights, seed, Option("out", "results"), Option("loot", null));
                return 0;
            case "check":
                return Checks.Run(library, AllParties());
            case "fight":
                ShowFight(library, bosses[0], int.Parse(Option("players", "2")), Option("tactic", "ausgewogen"), Enum.Parse<Difficulty>(Option("difficulty", "Advanced")), seed);
                return 0;
            default:
                Console.WriteLine("dotnet run -c Release -- sweep [--boss 1,2] [--fights 100] [--out results] [--loot results/loot.csv]");
                Console.WriteLine("dotnet run -c Release -- fight --boss 1 [--players 2] [--tactic defensiv|ausgewogen|aggressiv] [--difficulty Advanced] [--seed 1]");
                Console.WriteLine("dotnet run -c Release -- check");
                return 1;
        }
    }

    // Every group of 2, 3 and 4 heroes. The box has every hero and every class once.
    public static List<(HeroType, ClassType)[]> AllParties()
    {
        var parties = new List<(HeroType, ClassType)[]>();
        for (int size = 2; size <= 4; size++)
            foreach (HeroType[] heroes in Subsets(Heroes, size))
                foreach (ClassType[] classes in Arrangements(Classes, size))
                    parties.Add(heroes.Zip(classes).ToArray());
        return parties;
    }

    private static IEnumerable<T[]> Subsets<T>(T[] items, int size) =>
        Enumerable.Range(0, 1 << items.Length).Where(mask => System.Numerics.BitOperations.PopCount((uint)mask) == size)
            .Select(mask => items.Where((_, index) => (mask >> index & 1) == 1).ToArray());

    private static IEnumerable<T[]> Arrangements<T>(T[] items, int size) => size == 0
        ? new[] { Array.Empty<T>() }
        : Arrangements(items, size - 1).SelectMany(start => items.Except(start).Select(item => start.Append(item).ToArray()));

    private static string FindProject()
    {
        for (DirectoryInfo folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder != null; folder = folder.Parent)
            if (Directory.Exists(Path.Combine(folder.FullName, "Assets", "Resources", "Cards")))
                return folder.FullName;
        throw new DirectoryNotFoundException("Start the simulator inside the project or pass --project.");
    }

    private static void ShowFight(Library library, BossData boss, int players, string tactic, Difficulty difficulty, int seed)
    {
        var parties = AllParties().Where(party => party.Length == players).ToList();
        var battle = new Battle(library, new BattleSetup
        {
            Boss = boss,
            Difficulty = difficulty,
            Tactic = Tactic.All.Single(entry => entry.Name == tactic),
            Party = parties[seed % parties.Count]
        }, seed)
        { Log = Console.WriteLine };
        foreach (Seat seat in battle.Table.Seats)
            Console.WriteLine($"{seat.Player.DisplayName}: {seat.Player.MaxHealth} LP, {seat.BaseHandLimit} Handkarten, {seat.Deck.Length} Karten, Loot: {string.Join(", ", seat.Loot.Select(card => card.cardName))}");
        battle.Game.OnRoundChanged += round => Console.WriteLine($"== Runde {round}, Boss {battle.Game.Boss.CurrentHP}/{battle.Game.Boss.MaxHP}, " +
            string.Join(", ", battle.Table.Seats.Select(seat => $"{seat.Player.DisplayName} {seat.Player.Health} LP {seat.Hand.Count} Karten Gift {seat.Player.GetTokens(StatusEffectType.Poison)}")));
        BattleResult result = battle.Play();
        Console.WriteLine($"{(result.IsVictory ? "SIEG" : "NIEDERLAGE")} in Runde {result.Rounds}, Boss {result.BossHealthLeft:P0}");
    }
}
