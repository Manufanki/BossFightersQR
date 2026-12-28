// How a boss effect targets players.
public enum BossTargetMode
{
    AllPlayers,
    ActivePlayer,
    RandomPlayer
}

public static class BossTargetModeExtensions
{
    public static string Describe(this BossTargetMode mode, Player target)
    {
        if (mode == BossTargetMode.AllPlayers)
            return "all heroes";

        return target != null ? $"Player {target.PlayerNumber}" : "the active player";
    }
}
