using System;

// Restores boss HP instantly, capped at max HP.
[Serializable]
public class BossHealEffect : BossEffect
{
    public BossEffectValue amount;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int healing = context.Evaluate(amount);
        return new PreparedBossEffect(Texts.Format($"Der Boss heilt sich um {healing}."), amount.IsVariable,
            () => context.Boss.Heal(healing));
    }

    public override void Check(BossNames names) => amount.Check(names);
}
