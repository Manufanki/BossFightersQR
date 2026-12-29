using System;

// Restores health, or costs health if the value is negative.
[Serializable]
public class HealCardEffect : CardEffect
{
    public EffectValue healing;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(healing);
        if (context.Heroes.IsAutomatic)
        {
            targetMode.Affect(context, amount < 0 ? $"loses {-amount} health" : $"recovers {amount} health",
                player => context.Heroes.Heal(player, amount));
            return;
        }

        context.Report(amount < 0
            ? $"{targetMode.Describe(context)} lose {-amount} health on their counter(s)."
            : $"{targetMode.Describe(context)} recover {amount} health on their counter(s).");
    }
}
