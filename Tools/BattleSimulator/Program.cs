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

        string folder = Option("project", null) ?? FindProject();
        var project = new ProjectFiles(folder);
        BossData[] bosses = Option("boss", null) is string chosen
            ? chosen.Split(',').Select(name => project.Bosses.Single(boss => boss.rank.ToString() == name || boss.name == name)).ToArray()
            : project.Bosses.ToArray();
        SimulationCards library = project.Cards;
        int fights = int.Parse(Option("fights", "100"));
        int seed = int.Parse(Option("seed", "1"));

        switch (args.FirstOrDefault())
        {
            case "texts":
                return UpdateTexts(folder, project, args.Contains("--check"));
            case "sweep":
                Sweep.Run(library, bosses, AllParties(), fights, seed, Option("out", "results"), Option("loot", null));
                return 0;
            case "analyze":
                foreach (BossData boss in bosses)
                    Analyze(library, boss, Enum.Parse<Difficulty>(Option("difficulty", "Advanced")), int.Parse(Option("players", "2")), float.Parse(Option("seconds", "3")), seed);
                return 0;
            case "ranks":
                RankTable.Run(library, bosses, HeroTactic.All.Single(entry => entry.Name == Option("tactic", "ausgewogen")), int.Parse(Option("repeats", "3")), seed, Option("out", "results"));
                return 0;
            case "format":
                return Checks.RunFormat(bosses);
            case "generate":
                return Checks.RunGenerated(library, int.Parse(Option("bosses", "22")), seed, args.Contains("--show"));
            case "random":
                return Checks.RunRandom(library, AllParties(), int.Parse(Option("bosses", "2000")), seed);
            case "check":
                return Checks.Run(project, AllParties());
            case "virtual":
                return Checks.RunVirtual(project, int.Parse(Option("fights", "40")), seed);
            case "online":
                return Checks.RunOnline(project, int.Parse(Option("fights", "20")), seed);
            case "fight":
                if (Option("language", "de") == "en")
                {
                    Texts.Use(Language.English, PoFile.Read(File.ReadAllText(Path.Combine(folder, TextCollector.English))));
                    BossTexts.Translate(bosses[0]);
                }
                ShowFight(library, bosses[0], int.Parse(Option("players", "2")), Option("tactic", "ausgewogen"), Enum.Parse<Difficulty>(Option("difficulty", "Advanced")), seed);
                return 0;
            default:
                Console.WriteLine("dotnet run -c Release -- analyze --boss 4 [--players 2] [--difficulty Advanced] [--seconds 3]");
                Console.WriteLine("dotnet run -c Release -- ranks [--boss 1,2] [--tactic defensiv|ausgewogen|aggressiv] [--out results]");
                Console.WriteLine("dotnet run -c Release -- sweep [--boss 1,2] [--fights 100] [--out results] [--loot results/loot.csv]");
                Console.WriteLine("dotnet run -c Release -- fight --boss 1 [--players 2] [--tactic defensiv|ausgewogen|aggressiv] [--difficulty Advanced] [--seed 1] [--language en]");
                Console.WriteLine("dotnet run -c Release -- check");
                Console.WriteLine("dotnet run -c Release -- format [--boss 1,2]");
                Console.WriteLine("dotnet run -c Release -- generate [--bosses 22] [--show]");
                Console.WriteLine("dotnet run -c Release -- random [--bosses 2000]");
                Console.WriteLine("dotnet run -c Release -- virtual [--fights 40]");
                Console.WriteLine("dotnet run -c Release -- online [--fights 20]");
                Console.WriteLine("dotnet run -c Release -- texts [--check]");
                return 1;
        }
    }

    // The same as the menu entry "Texte einsammeln" in Unity. With --check nothing is written.
    private static int UpdateTexts(string folder, ProjectFiles project, bool onlyChecks)
    {
        var texts = new TextCollector(folder);
        texts.AddCode();
        texts.AddScreens();
        project.AddTexts(texts);
        string path = System.IO.Path.Combine(folder, TextCollector.English);
        PoFile translation = PoFile.Read(System.IO.File.ReadAllText(path));
        if (!onlyChecks)
        {
            translation = texts.Update(translation);
            System.IO.File.WriteAllText(path, translation.Write());
        }
        List<string> problems = texts.FindProblems(translation);
        foreach (string problem in problems)
            Console.WriteLine(problem);
        Console.WriteLine($"{translation.Entries.Count} texts, {problems.Count} problems");
        return problems.Count == 0 ? 0 : 1;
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

    // One thread only, as in the browser.
    private static void Analyze(SimulationCards cards, BossData boss, Difficulty difficulty, int players, float seconds, int seed)
    {
        var analysis = new BossAnalysis(cards, new AnalysisSetup { Boss = boss, Difficulty = difficulty, Heroes = players }, seed);
        var watch = Stopwatch.StartNew();
        analysis.Run(seconds);
        Console.WriteLine($"{boss.bossName}, {difficulty}, {players} heroes: {analysis.Fights} fights in {watch.Elapsed.TotalSeconds:F1} s");
        foreach (RankResult rank in analysis.Ranks)
            Console.WriteLine($"  Rank {rank.Rank,2}: {rank.WinRate,4:P0} +-{rank.Margin * 100,2:F0}  {rank.AverageRounds,4:F1} rounds  {rank.Verdict}");
    }

    private static void ShowFight(SimulationCards library, BossData boss, int players, string tactic, Difficulty difficulty, int seed)
    {
        var parties = AllParties().Where(party => party.Length == players).ToList();
        var battle = new SimulatedBattle(library, new SimulationSetup
        {
            Boss = boss,
            Difficulty = difficulty,
            Tactic = HeroTactic.All.Single(entry => entry.Name == tactic),
            Party = parties[seed % parties.Count]
        }, seed)
        { Log = Console.WriteLine };
        foreach (SimulatedSeat seat in battle.Table.Seats)
            Console.WriteLine($"{seat.Player.DisplayName}: {seat.Player.MaxHealth} LP, {seat.BaseHandLimit} Handkarten, {seat.Deck.Length} Karten, Loot: {string.Join(", ", seat.Loot.Select(card => card.cardName))}");
        battle.Game.OnRoundChanged += round => Console.WriteLine($"== Runde {round}, Boss {battle.Game.Boss.CurrentHP}/{battle.Game.Boss.MaxHP}, " +
            string.Join(", ", battle.Table.Seats.Select(seat => $"{seat.Player.DisplayName} {seat.Player.Health} LP {seat.Hand.Count} Karten Gift {seat.Player.GetTokens(StatusEffectType.Poison)}")));
        SimulationResult result = battle.Play();
        Console.WriteLine($"{(result.IsVictory ? "SIEG" : "NIEDERLAGE")} in Runde {result.Rounds}, Boss {result.BossHealthLeft:P0}");
    }
}
