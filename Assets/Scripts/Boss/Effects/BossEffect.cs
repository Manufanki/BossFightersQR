using System;
using System.Collections.Generic;

// Base class for modular boss effects. To add an effect, create a [Serializable] subclass and
// implement Prepare; nothing else has to change.
[Serializable]
public abstract class BossEffect
{
    // Rolls all targets and values and returns the text to show plus the matching effect.
    public abstract PreparedBossEffect Prepare(IBossEffectContext context);

    // Effects inside this one, for effects that let the players or chance decide.
    public virtual IEnumerable<BossEffect> Children => Array.Empty<BossEffect>();

    // Reports names that do not exist on the boss.
    public virtual void Check(BossNames names) { }
}
