using System;

// The boss loses health without being hit: neither shields nor parts protect it.
[Serializable]
public class BossLoseHealthEffect : BossEffect
{
    public BossEffectValue amount;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int loss = context.Evaluate(amount);
        return new PreparedBossEffect(Texts.Format($"Der Boss verliert {loss} Leben."), amount.IsVariable, () => context.Boss.LoseHP(loss));
    }

    public override void Check(BossNames names) => amount.Check(names);
}
