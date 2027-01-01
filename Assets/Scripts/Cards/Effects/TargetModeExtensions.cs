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
    // consequence says what happens to each of them, e.g. "3 Leben zurück".
    public static void Affect(this TargetMode mode, IEffectContext context, string consequence, Question about, Action<Player> apply)
    {
        if (mode.TryReusePrevious(context, out Player previous))
        {
            context.Announce($"{previous.DisplayName}: {consequence}.", () => apply(previous));
            return;
        }

        switch (mode)
        {
            case TargetMode.ActivePlayer:
                context.Announce($"{context.Player.DisplayName}: {consequence}.", () => apply(context.Player));
                break;
            case TargetMode.AllPlayers:
                context.Announce(Texts.Format($"Alle Helden: {consequence}."), () =>
                {
                    foreach (Player player in context.Heroes.Players)
                        apply(player);
                });
                break;
            default:
                Player first = null;
                context.ChoosePlayer(Texts.Format($"Wählt einen Helden: {consequence}."), about, target =>
                {
                    first = target;
                    apply(target);
                });
                if (mode == TargetMode.TwoPlayers && context.Heroes.Players.Count > 1)
                    context.ChoosePlayer(Texts.Format($"Wählt einen weiteren Helden: {consequence}."),
                        about.Kind == QuestionKind.Heal ? new Question(QuestionKind.HealAnother, about.Amount) : about, apply, target => target != first);
                break;
        }
    }

    // Names the affected players for effects the players carry out themselves.
    public static string Describe(this TargetMode mode, IEffectContext context)
    {
        switch (mode)
        {
            case TargetMode.AllPlayers: return Texts.Get("Alle Helden");
            case TargetMode.TwoPlayers: return Texts.Get("Zwei Helden eurer Wahl");
            case TargetMode.OnePlayer: return Texts.Get("Ein Held eurer Wahl");
            case TargetMode.PreviousTarget:
                return context.PreviousTarget != null ? $"{context.PreviousTarget.DisplayName}" : Texts.Get("Der zuvor gewählte Held");
            default: return $"{context.Player.DisplayName}";
        }
    }
}
