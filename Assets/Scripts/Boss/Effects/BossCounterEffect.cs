using System;
using UnityEngine;

public enum BossCounterChange { Add, Subtract, SetTo }

// Changes a counter the boss remembers during the fight. The players see it, unless its name
// starts with an underscore.
[Serializable]
public class BossCounterEffect : BossEffect
{
    public string counter;
    public BossCounterChange change;
    public BossEffectValue amount = new BossEffectValue { constant = 1 };

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int value = context.Evaluate(amount);
        int now = context.Boss.GetCounter(counter);
        int next = change == BossCounterChange.SetTo ? value : change == BossCounterChange.Add ? now + value : Math.Max(0, now - value);
        return new PreparedBossEffect(BossController.IsVisibleCounter(counter) ? $"{counter}: {next}." : string.Empty,
            change != BossCounterChange.SetTo || amount.IsVariable, () => context.Boss.SetCounter(counter, next));
    }

    public override void Check(BossNames names)
    {
        names.CheckCounter(counter);
        amount.Check(names);
    }
}
