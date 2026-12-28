using System;

// Base class for modular boss effects. To add an effect, create a [Serializable] subclass and
// implement Prepare; nothing else has to change.
[Serializable]
public abstract class BossEffect
{
    // Rolls all targets and values and returns the text to show plus the matching effect.
    public abstract PreparedBossEffect Prepare(IBossEffectContext context);
}
