using System;

// Raises one boss shield by a configurable amount.
[Serializable]
public class BossShieldUpEffect : BossEffect
{
    public ShieldType shieldType = ShieldType.Melee;
    public BossEffectValue amount;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int increase = context.Evaluate(amount);
        return new PreparedBossEffect($"Boss {shieldType} shield increases by {increase}.", amount.IsRandom,
            () => context.Boss.IncreaseShield(shieldType, increase));
    }
}
