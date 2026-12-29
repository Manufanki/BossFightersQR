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
            $"Der Angriff steigt um {bonus} für {targetMode.Describe(target)}.",
            amount.IsRandom || targetMode == BossTargetMode.RandomPlayer,
            () =>
            {
                if (targetMode == BossTargetMode.AllPlayers)
                    context.Boss.AddAttackBonus(bonus);
                else
                    targetMode.ForEachTarget(context, target, player => context.Boss.AddAttackBonusForPlayer(player, bonus));
            },
            // A bonus for everybody strengthens the boss, it does not target a hero.
            targetMode == BossTargetMode.AllPlayers ? null : targetMode.GetTargets(context, target));
    }
}
