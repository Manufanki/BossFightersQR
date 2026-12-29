using System;

// The acting player chooses a player (including themselves) to take an immediate turn.
// With TargetMode.ActivePlayer it behaves like Lightning: the acting player gets the action.
[Serializable]
public class ExtraTurnCardEffect : CardEffect
{
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        if (targetMode == TargetMode.ActivePlayer)
        {
            context.Report($"Player {context.Player.PlayerNumber} takes an additional action immediately.",
                () => context.GrantExtraActions(1));
            return;
        }

        if (targetMode.TryReusePrevious(context, out Player previous))
        {
            context.Report($"Player {previous.PlayerNumber} takes an immediate turn.", () => context.GrantExtraTurn(previous));
            return;
        }

        context.ChoosePlayer("Choose a player to take an immediate turn (they may choose themselves).", context.GrantExtraTurn);
    }
}
