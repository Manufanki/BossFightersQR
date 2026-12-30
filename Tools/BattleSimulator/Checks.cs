using System;
using System.Collections.Generic;
using System.Linq;

// Plays fights and compares the table with the rules after every single card.
public static class Checks
{
    public static int Run(Library library, List<(HeroType, ClassType)[]> parties)
    {
        var problems = new Dictionary<string, int>();
        void Require(bool isTrue, string problem)
        {
            if (!isTrue)
                problems[problem] = problems.GetValueOrDefault(problem) + 1;
        }

        Require(parties.Count == 192, $"72 + 96 + 24 groups expected, not {parties.Count}");
        Require(library.Loot.Count == 10 && library.Loot.Values.All(cards => cards.Length == 5), "every star has 5 loot cards");
        Require(library.GetCard(HeroType.Dwarf, 0).health == 14 && library.GetCard(HeroType.Dwarf, 5).health == 19, "health of the dwarf");
        foreach (BossData boss in library.Bosses)
            foreach (string problem in boss.FindProblems())
                Require(false, $"{boss.bossName}: {problem}");

        int fights = 0;
        int cards = 0;
        foreach (BossData boss in library.Bosses)
            foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
                for (int i = 0; i < 60; i++)
                {
                    var setup = new BattleSetup { Boss = boss, Difficulty = difficulty, Tactic = Tactic.All[i % 3], Party = parties[(i * 37 + (int)difficulty * 11) % parties.Count] };
                    var battle = new Battle(library, setup, i);
                    foreach (Seat seat in battle.Table.Seats)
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
                        Table table = current.Table;
                        foreach (Seat other in table.Seats)
                        {
                            List<CardData> own = other.AllCards.Where(entry => entry != library.Slime).ToList();
                            Require(own.Count == other.Deck.Length && own.ToHashSet().SetEquals(other.Deck), $"no card is lost or doubled ({card.cardName})");
                            Require(other.Player.Health <= other.Player.MaxHealth, "health never exceeds the start");
                        }
                        Require(table.SlimePile + table.Seats.Sum(other => other.Hand.Count(entry => entry == library.Slime)) == Table.SlimeCards, "20 slime cards");
                        Require(table.Potions >= 0, "one potion per hero");
                    };
                    battle.Game.OnPhaseChanged += phase =>
                    {
                        if (phase == GamePhase.DropCards)
                            foreach (Seat seat in battle.Table.Seats)
                                Require(seat.Hand.Count <= Math.Max(seat.HandLimit, seat.Hand.Count(card => card == library.Slime)) && seat.PlayArea.Count == 0, "hand limit after phase 6");
                        if (phase == GamePhase.DrawCards)
                            foreach (Seat seat in battle.Table.Seats)
                                Require(seat.Hand.Count >= seat.HandLimit || seat.DrawPile.Count + seat.DiscardPile.Count == 0, "full hand after phase 7");
                    };
                    BattleResult result = battle.Play();
                    Require(result.IsVictory == battle.Game.Boss.IsDefeated, "victory means a defeated boss");
                    Require(result.IsVictory || result.Rounds > 40 || battle.Game.Players.Any(player => player.Health == 0), "defeat means a defeated hero");

                    BattleResult again = new Battle(library, setup, i).Play();
                    Require(again.IsVictory == result.IsVictory && again.Rounds == result.Rounds && again.HeroHealthLeft == result.HeroHealthLeft, "the same seed gives the same fight");
                    fights++;
                }

        foreach ((string problem, int count) in problems)
            Console.WriteLine($"FAILED {count}x: {problem}");
        Console.WriteLine($"{fights} fights, {cards} cards checked, {problems.Count} problems");
        return problems.Count == 0 ? 0 : 1;
    }
}
