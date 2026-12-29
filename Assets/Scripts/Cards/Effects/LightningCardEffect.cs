using System;

// Grants the current player immediate additional actions.
[Serializable]
public class LightningCardEffect : CardEffect
{
    public int additionalActions = 1;

    public override void Resolve(IEffectContext context)
    {
        context.Report($"{context.Player.DisplayName} gains {additionalActions} additional action(s).",
            () => context.GrantExtraActions(additionalActions));
    }
}
