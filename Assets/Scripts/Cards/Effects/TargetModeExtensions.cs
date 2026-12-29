using System;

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

    // Lets the players choose the targets if necessary and runs the action for each of them.
    // consequence completes a sentence about one player, e.g. "recovers 3 health".
    public static void Affect(this TargetMode mode, IEffectContext context, string consequence, Action<Player> apply)
    {
        if (mode.TryReusePrevious(context, out Player previous))
        {
            context.Report($"Player {previous.PlayerNumber} {consequence}.", () => apply(previous));
            return;
        }

        switch (mode)
        {
            case TargetMode.ActivePlayer:
                context.Report($"Player {context.Player.PlayerNumber} {consequence}.", () => apply(context.Player));
                break;
            case TargetMode.AllPlayers:
                context.Report($"Every player {consequence}.", () =>
                {
                    foreach (Player player in context.Heroes.Players)
                        apply(player);
                });
                break;
            default:
                Player first = null;
                context.ChoosePlayer($"Choose a player who {consequence}.", target =>
                {
                    first = target;
                    apply(target);
                });
                if (mode == TargetMode.TwoPlayers && context.Heroes.Players.Count > 1)
                    context.ChoosePlayer($"Choose another player who {consequence}.", apply, target => target != first);
                break;
        }
    }

    // Names the affected players for effects the players carry out themselves.
    public static string Describe(this TargetMode mode, IEffectContext context)
    {
        switch (mode)
        {
            case TargetMode.AllPlayers: return "All players";
            case TargetMode.TwoPlayers: return "Two chosen players";
            case TargetMode.OnePlayer: return "One chosen player";
            case TargetMode.PreviousTarget:
                return context.PreviousTarget != null ? $"Player {context.PreviousTarget.PlayerNumber}" : "The player chosen before";
            default: return $"Player {context.Player.PlayerNumber}";
        }
    }
}
