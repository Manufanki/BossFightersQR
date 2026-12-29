using System;

// Removes status tokens, e.g. poison, from heroes.
[Serializable]
public class RemoveStatusCardEffect : CardEffect
{
    public EffectValue tokensToRemove;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(tokensToRemove);
        if (context.Heroes.IsAutomatic)
        {
            targetMode.Affect(context, $"removes up to {amount} status token(s)",
                player => context.Heroes.RemoveTokens(player, amount));
            return;
        }

        context.Report($"{targetMode.Describe(context)} may remove {amount} status token(s).");
    }
}
