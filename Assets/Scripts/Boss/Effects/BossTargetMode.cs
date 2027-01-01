using System;
using System.Collections.Generic;
using System.Linq;

// How a boss effect targets players. Assets store the numbers, so new modes go to the end.
public enum BossTargetMode
{
    AllPlayers,

    // The hero who caused the ability, or whose turn it is.
    ActivePlayer,
    RandomPlayer,
    MostHealth,
    LeastHealth,
    TwoRandomPlayers,
    OtherPlayers,
    MostTokens,

    // The hero with the mark of the boss, see BossMarkHeroEffect.
    MarkedPlayer,
    // Everybody except the marked hero.
    UnmarkedPlayers
}

// The heroes an ability hits, already rolled.
public sealed class BossTargets
{
    public IReadOnlyList<Player> Players { get; }
    public string Description { get; }

    // The players cannot know them from a fixed text.
    public bool IsRolled { get; }

    // False if only the players know who is meant, because the app does not track the heroes.
    public bool IsKnown { get; }

    public BossTargets(IEnumerable<Player> players, string description = null, bool isRolled = false, bool isKnown = true)
    {
        Players = players.ToArray();
        Description = description ?? string.Join(Texts.Get(" und "), Players.Select(player => player.DisplayName));
        IsRolled = isRolled;
        IsKnown = isKnown;
    }
}

public static class BossTargetModeExtensions
{
    // Of several heroes who fit, one is drawn.
    public static BossTargets Resolve(this BossTargetMode mode, HeroTracker heroes, Player active, IRandom random, Player marked = null)
    {
        IReadOnlyList<Player> all = heroes.Players;
        switch (mode)
        {
            case BossTargetMode.ActivePlayer:
                return active != null ? new BossTargets(new[] { active }) : new BossTargets(Array.Empty<Player>(), Texts.Get("den aktiven Helden"));
            case BossTargetMode.RandomPlayer:
                return new BossTargets(all.Count > 0 ? new[] { Draw(all, random) } : Array.Empty<Player>(), isRolled: true);
            case BossTargetMode.TwoRandomPlayers:
                if (all.Count <= 2)
                    return new BossTargets(all, Texts.Get("alle Helden"));
                Player first = Draw(all, random);
                return new BossTargets(new[] { first, Draw(all.Where(player => player != first).ToArray(), random) }, isRolled: true);
            case BossTargetMode.OtherPlayers:
                return new BossTargets(all.Where(player => player != active),
                    active != null ? Texts.Format($"alle Helden außer {active.DisplayName}") : Texts.Get("alle anderen Helden"));
            case BossTargetMode.MarkedPlayer:
                return marked != null ? new BossTargets(new[] { marked }, isRolled: true) : new BossTargets(Array.Empty<Player>(), Texts.Get("niemanden"));
            case BossTargetMode.UnmarkedPlayers:
                return new BossTargets(all.Where(player => player != marked), Texts.Get("alle anderen Helden"));
            case BossTargetMode.MostHealth:
                return FindExtreme(heroes, player => player.Health, Texts.Get("den Helden mit den meisten Leben"), random);
            case BossTargetMode.LeastHealth:
                return FindExtreme(heroes, player => -player.Health, Texts.Get("den Helden mit den wenigsten Leben"), random);
            case BossTargetMode.MostTokens:
                return FindExtreme(heroes, player => Player.TokenTypes.Sum(player.GetTokens), Texts.Get("den Helden mit den meisten Markern"), random);
            default:
                return new BossTargets(all, Texts.Get("alle Helden"));
        }
    }

    private static BossTargets FindExtreme(HeroTracker heroes, Func<Player, int> value, string description, IRandom random)
    {
        if (!heroes.IsAutomatic || heroes.Players.Count == 0)
            return new BossTargets(Array.Empty<Player>(), description, isKnown: false);

        int highest = heroes.Players.Max(value);
        Player found = Draw(heroes.Players.Where(player => value(player) == highest).ToArray(), random);
        return new BossTargets(new[] { found }, $"{description} ({found.DisplayName})", isRolled: true);
    }

    private static Player Draw(IReadOnlyList<Player> players, IRandom random) =>
        players.Count == 1 ? players[0] : players[random.Range(0, players.Count)];
}
