using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// Plays fights and compares the table with the rules after every single card.
public static class Checks
{
    // Random taps with virtual cards against every boss at every rank: no fight may get stuck and no
    // card may get lost.
    // Saves and loads every boss and shows its abilities in words.
    public static int RunFormat(IEnumerable<BossData> bosses)
    {
        int problems = 0;
        foreach (BossData boss in bosses)
        {
            string text = BossFormat.Write(boss);
            string again = BossFormat.Write(BossFormat.Read(text));
            bool isSame = text == again;
            problems += isSame ? 0 : 1;
            Console.WriteLine($"# {boss.bossName}: {text.Length} letters, {(isSame ? "same after loading" : "DIFFERENT after loading")}");
            Console.WriteLine(BossWords.DescribeAbilities(boss));
            Console.WriteLine();
        }
        return problems;
    }

    // Bosses from the editor: each must be free of mistakes, survive saving and be winnable once its
    // health is balanced for the group that is allowed to fight it.
    public static int RunGenerated(SimulationCards cards, int bosses, int seed, bool isShown)
    {
        int problems = 0;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < bosses; i++)
        {
            int rank = i % (HeroGroup.MaxRank + 1);
            BossData boss = BossGenerator.Create(new SystemRandom(seed + i), rank);
            foreach (BossProblem problem in BossCheck.Run(boss))
            {
                problems++;
                Console.WriteLine($"{boss.bossName}: {problem.Text}");
            }
            string text = BossFormat.Write(boss);
            problems += text == BossFormat.Write(BossFormat.Read(text)) ? 0 : 1;
            var balancer = new BossBalancer(cards, new AnalysisSetup { Boss = boss }, Math.Max(0, rank - 1), 0.5f, 6);
            balancer.Run(60);
            Console.WriteLine($"{rank,2} {boss.bossName,-26} {boss.maxHP,3} -> {balancer.Health,3} health, {balancer.WinRate:P0}, {balancer.AverageRounds:F1} rounds, attacks +{balancer.AttackRaise}{(balancer.IsReached ? "" : " NOT REACHED")}");
            if (isShown)
                Console.WriteLine(boss.abilities + "\n");
        }
        Console.WriteLine($"{bosses} bosses in {watch.Elapsed.TotalSeconds:F1} s, {problems} problems");
        return problems;
    }

    public static int RunVirtual(ProjectFiles project, int fights, int seed)
    {
        CardData[] cards = project.Cards.All.Where(card => card != project.Cards.Pass).ToArray();
        var parties = Program.AllParties();
        var problems = new ConcurrentBag<string>();
        var played = new ConcurrentBag<CardData>();
        Parallel.ForEach(project.Bosses.SelectMany(boss => Enumerable.Range(0, fights).Select(number => (boss, number))), fight =>
        {
            int fightSeed = seed * 1000 + fight.number + fight.boss.rank * 100000;
            (HeroType hero, ClassType heroClass)[] party = parties[fightSeed * 7 % parties.Count];
            try
            {
                var bot = new VirtualFightBot(fight.boss, party.Select(member => new PartyMember { hero = member.hero, heroClass = member.heroClass }).ToList(),
                    cards, project.Cards.HeroCards, project.Cards.Curses, fight.number % 11, fightSeed, fight.number % 2 == 0);
                bot.Play();
                foreach (CardData card in bot.PlayedCards)
                    played.Add(card);
                foreach (string problem in bot.Problems)
                    problems.Add($"{fight.boss.bossName}, seed {fight.number}: {problem}");
            }
            catch (Exception exception)
            {
                problems.Add($"{fight.boss.bossName}, seed {fight.number}: {exception}");
            }
        });
        foreach (string problem in problems.Distinct().Take(20))
            Console.WriteLine(problem);
        CardData[] never = cards.Where(card => !card.isItem).Except(played).ToArray();
        Console.WriteLine($"{project.Bosses.Count * fights} fights, {problems.Count} problems, never seen in play: {string.Join(", ", never.Select(card => card.cardName))}");
        return problems.IsEmpty ? 0 : 1;
    }

    // Two to four devices with a slow connection, lost answers and reloaded pages play together online:
    // all of them must always show the same fight.
    public static int RunOnline(ProjectFiles project, int fights, int seed)
    {
        CardData[] cards = project.Cards.All.Where(card => card != project.Cards.Pass).ToArray();
        var parties = Program.AllParties();
        var problems = new ConcurrentBag<string>();
        var moves = new ConcurrentBag<int>();
        Parallel.ForEach(project.Bosses.SelectMany(boss => Enumerable.Range(0, fights).Select(number => (boss, number))), fight =>
        {
            int fightSeed = seed * 1000 + fight.number + fight.boss.rank * 100000;
            (HeroType hero, ClassType heroClass)[] party = parties[fightSeed * 7 % parties.Count];
            try
            {
                var bot = new OnlineFightBot(fight.boss, party.Select(member => new PartyMember { hero = member.hero, heroClass = member.heroClass }).ToList(),
                    cards, project.Cards.HeroCards, project.Cards.Curses, fight.number % 11, fightSeed);
                bot.Play();
                moves.Add(bot.Moves);
                foreach (string problem in bot.Problems)
                    problems.Add($"{fight.boss.bossName}, seed {fight.number}: {problem}");
            }
            catch (Exception exception)
            {
                problems.Add($"{fight.boss.bossName}, seed {fight.number}: {exception}");
            }
        });
        foreach (string problem in problems.Distinct().Take(20))
            Console.WriteLine(problem);
        Console.WriteLine($"{project.Bosses.Count * fights} online fights, {moves.Count(count => count > 0)} finished with {moves.Where(count => count > 0).DefaultIfEmpty().Average():F0} moves each, {problems.Count} problems");
        return problems.IsEmpty ? 0 : 1;
    }

    public static int Run(ProjectFiles project, List<(HeroType, ClassType)[]> parties)
    {
        SimulationCards library = project.Cards;
        var problems = new Dictionary<string, int>();
        void Require(bool isTrue, string problem)
        {
            if (!isTrue)
                problems[problem] = problems.GetValueOrDefault(problem) + 1;
        }

        Require(parties.Count == 192, $"72 + 96 + 24 groups expected, not {parties.Count}");
        Require(library.Loot.Count == 10 && library.Loot.Values.All(cards => cards.Length == 5), "every star has 5 loot cards");
        Require(library.GetCard(HeroType.Dwarf, 0).health == 14 && library.GetCard(HeroType.Dwarf, 5).health == 19, "health of the dwarf");
        foreach (BossData boss in project.Bosses)
            foreach (string problem in boss.FindProblems())
                Require(false, $"{boss.bossName}: {problem}");

        int fights = 0;
        int cards = 0;
        foreach (BossData boss in project.Bosses)
            foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
                for (int i = 0; i < 60; i++)
                {
                    var setup = new SimulationSetup { Boss = boss, Difficulty = difficulty, Tactic = HeroTactic.All[i % 3], Party = parties[(i * 37 + (int)difficulty * 11) % parties.Count] };
                    var battle = new SimulatedBattle(library, setup, i);
                    foreach (SimulatedSeat seat in battle.Table.Seats)
                    {
                        Require(seat.Loot.Length == Math.Max(0, boss.rank - 1), "one loot card of every star below the boss");
                        for (int stars = 1; stars < boss.rank; stars++)
                            Require(seat.Loot.Count(card => library.Loot[stars].Contains(card)) == 1, "exactly one loot card per star");
                        Require(seat.Deck.Length >= 20, "at least 20 cards in a deck");
                        Require(seat.Hand.Count == seat.BaseHandLimit, "the first hand is as big as the limit");
                    }
                    Require(battle.Table.Seats.SelectMany(seat => seat.Loot).Distinct().Count() == battle.Table.Seats.Sum(seat => seat.Loot.Length), "every loot card exists once");

                    battle.OnCardPlayed = (current, seat, card) =>
                    {
                        cards++;
                        SimulatedTable table = current.Table;
                        foreach (SimulatedSeat other in table.Seats)
                        {
                            List<CardData> own = other.AllCards.Where(entry => entry != library.Slime).ToList();
                            Require(own.Count == other.Deck.Length && own.ToHashSet().SetEquals(other.Deck), $"no card is lost or doubled ({card.cardName})");
                            Require(other.Player.Health <= other.Player.MaxHealth, "health never exceeds the start");
                        }
                        Require(table.SlimePile + table.Seats.Sum(other => other.Hand.Count(entry => entry == library.Slime)) == SimulatedTable.SlimeCards, "20 slime cards");
                        Require(table.Potions >= 0, "one potion per hero");
                    };
                    battle.Game.OnPhaseChanged += phase =>
                    {
                        if (phase == GamePhase.DropCards)
                            foreach (SimulatedSeat seat in battle.Table.Seats)
                                Require(seat.Hand.Count <= Math.Max(seat.HandLimit, seat.Hand.Count(card => card == library.Slime)) && seat.PlayArea.Count == 0, "hand limit after phase 6");
                        if (phase == GamePhase.DrawCards)
                            foreach (SimulatedSeat seat in battle.Table.Seats)
                                Require(seat.Hand.Count >= seat.HandLimit || seat.DrawPile.Count + seat.DiscardPile.Count == 0, "full hand after phase 7");
                    };
                    SimulationResult result = battle.Play();
                    Require(!result.IsStuck, "every fight ends");
                    Require(result.IsVictory == battle.Game.Boss.IsDefeated, "victory means a defeated boss");
                    Require(result.IsVictory || result.Rounds > 40 || battle.Game.Players.Any(player => player.Health == 0), "defeat means a defeated hero");

                    SimulationResult again = new SimulatedBattle(library, setup, i).Play();
                    Require(again.IsVictory == result.IsVictory && again.Rounds == result.Rounds && again.HeroHealthLeft == result.HeroHealthLeft, "the same seed gives the same fight");
                    fights++;
                }

        foreach ((string problem, int count) in problems)
            Console.WriteLine($"FAILED {count}x: {problem}");
        Console.WriteLine($"{fights} fights, {cards} cards checked, {problems.Count} problems");
        return problems.Count == 0 ? 0 : 1;
    }

    // Every boss that can be built must be testable: no exception and no fight without an end.
    public static int RunRandom(SimulationCards cards, List<(HeroType, ClassType)[]> parties, int bosses, int seed)
    {
        var problems = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();
        int wins = 0, fights = 0, stuck = 0;
        double slowest = 0;
        System.Threading.Tasks.Parallel.For(seed, seed + bosses, number =>
        {
            BossData boss = RandomBoss.Create(number);
            for (int i = 0; i < 6; i++)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    SimulationResult result = new SimulatedBattle(cards, new SimulationSetup
                    {
                        Boss = boss, Difficulty = (Difficulty)(i % 4), Party = parties[(number * 31 + i) % parties.Count], Rank = i * 2, Tactic = HeroTactic.All[i % 3]
                    }, i).Play();
                    System.Threading.Interlocked.Increment(ref fights);
                    if (result.IsVictory)
                        System.Threading.Interlocked.Increment(ref wins);
                    if (result.IsStuck)
                    {
                        System.Threading.Interlocked.Increment(ref stuck);
                        problems.TryAdd($"stuck: boss {number}", 0);
                    }
                }
                catch (Exception error)
                {
                    problems.AddOrUpdate(error.GetType().Name + ": " + error.Message + "\n" + string.Join("\n", error.StackTrace.Split('\n').Take(3)) + $"\n   boss {number}", 1, (_, count) => count + 1);
                }
                lock (problems)
                    slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds);
            }
        });
        foreach (string problem in problems.Keys.OrderBy(text => text).Take(12))
            Console.WriteLine($"FAILED {problem}");
        Console.WriteLine($"{bosses} random bosses, {fights} fights, {wins} wins, {stuck} without an end, slowest {slowest:F0} ms, {problems.Count} problems");
        return problems.Count == 0 ? 0 : 1;
    }
}
