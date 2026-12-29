// Shared targeting rules of card effects.
public static class TargetModeExtensions
{
    // PreviousTarget reuses the player chosen earlier on the same card. Returns false when a
    // player still has to be chosen, also if no earlier effect picked one.
    public static bool TryReusePrevious(this TargetMode mode, IEffectContext context, out Player target)
    {
        target = mode == TargetMode.PreviousTarget ? context.PreviousTarget : null;
        return target != null;
    }

    // Names the affected players for effects the players carry out themselves.
    public static string Describe(this TargetMode mode, Player actingPlayer)
    {
        switch (mode)
        {
            case TargetMode.AllPlayers: return "All players";
            case TargetMode.TwoPlayers: return "Two chosen players";
            case TargetMode.OnePlayer: return "One chosen player";
            default: return $"Player {actingPlayer.PlayerNumber}";
        }
    }
}
