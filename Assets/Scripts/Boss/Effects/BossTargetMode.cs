using System;

// How a boss effect targets players.
public enum BossTargetMode
{
    AllPlayers,
    ActivePlayer,
    RandomPlayer
}

public static class BossTargetModeExtensions
{
    // Runs the action for every affected hero.
    public static void ForEachTarget(this BossTargetMode mode, IBossEffectContext context, Player target, Action<Player> apply)
    {
        if (mode != BossTargetMode.AllPlayers)
        {
            if (target != null)
                apply(target);
            return;
        }

        foreach (Player player in context.Heroes.Players)
            apply(player);
    }

    public static string Describe(this BossTargetMode mode, Player target)
    {
        if (mode == BossTargetMode.AllPlayers)
            return "all heroes";

        return target != null ? $"Player {target.PlayerNumber}" : "the active player";
    }
}
