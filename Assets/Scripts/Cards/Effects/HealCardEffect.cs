using System;

// Restores health; players apply it to their physical Health counter.
[Serializable]
public class HealCardEffect : CardEffect
{
    public EffectValue healing;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        // Hero health is intentionally tracked on physical counters, not in the app.
        context.Report($"{targetMode.Describe(context.Player)} recover {context.Evaluate(healing)} health on their counter(s).");
    }
}
