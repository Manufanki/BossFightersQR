using System;

// Restores boss HP instantly, capped at max HP.
[Serializable]
public class BossHealEffect : BossEffect
{
    public BossEffectValue amount;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int healing = context.Evaluate(amount);
        return new PreparedBossEffect($"Boss recovers {healing} HP.", amount.IsRandom,
            () => context.Boss.Heal(healing));
    }
}
