using System;

// Lowers all attacks of the boss, e.g. as a reward for defeating a part.
[Serializable]
public class BossAttackDownEffect : BossEffect
{
    public BossEffectValue amount;
    public BossDuration duration;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int reduction = context.Evaluate(amount);
        string until = duration == BossDuration.Lasting ? "für den restlichen Kampf" : "für diese Runde";
        return new PreparedBossEffect($"Die Angriffe des Bosses sinken {until} um {reduction}.", amount.IsVariable, () =>
        {
            if (duration == BossDuration.Lasting)
                context.Boss.ReduceAttackBonus(reduction);
            else
                context.Boss.ReduceAttacksThisRound(context.Heroes.Players, reduction);
        });
    }

    public override void Check(BossNames names) => amount.Check(names);
}
