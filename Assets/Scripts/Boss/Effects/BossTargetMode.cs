using System;
using System.Collections.Generic;
using System.Linq;

// How a boss effect targets players.
public enum BossTargetMode
{
    AllPlayers,
    ActivePlayer,
    RandomPlayer
}

public static class BossTargetModeExtensions
{
    public static IEnumerable<Player> GetTargets(this BossTargetMode mode, IBossEffectContext context, Player target)
    {
        if (mode == BossTargetMode.AllPlayers)
            return context.Heroes.Players;

        return target != null ? new[] { target } : Array.Empty<Player>();
    }

    // Runs the action for every affected hero who is not protected.
    public static void ForEachTarget(this BossTargetMode mode, IBossEffectContext context, Player target, Action<Player> apply)
    {
        foreach (Player player in mode.GetTargets(context, target).Where(player => !context.IsProtected(player)))
            apply(player);
    }

    public static string Describe(this BossTargetMode mode, Player target)
    {
        if (mode == BossTargetMode.AllPlayers)
            return "alle Helden";

        return target != null ? $"{target.DisplayName}" : "den aktiven Helden";
    }
}
