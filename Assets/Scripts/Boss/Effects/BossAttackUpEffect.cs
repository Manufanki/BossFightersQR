using System;

// Increases the boss's bonus attack damage, added to every attack it plans.
[Serializable]
public class BossAttackUpEffect : BossEffect
{
    public BossTargetMode targetMode = BossTargetMode.AllPlayers;
    public BossEffectValue amount;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int bonus = context.Evaluate(amount);
        Player target = context.ResolveTarget(targetMode);

        return new PreparedBossEffect(
            $"Boss attack damage increases by {bonus} for {targetMode.Describe(target)}.",
            amount.IsRandom || targetMode == BossTargetMode.RandomPlayer,
            () =>
            {
                if (targetMode == BossTargetMode.AllPlayers)
                    context.Boss.AddAttackBonus(bonus);
                else
                    context.Boss.AddAttackBonusForPlayer(target, bonus);
            });
    }
}
