using System;

// Deals instant damage to hero health: all players, the currently active player, or a random player.
[Serializable]
public class BossDamagePlayersEffect : BossEffect
{
    public BossTargetMode targetMode = BossTargetMode.AllPlayers;
    public BossEffectValue damage;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        Player target = context.ResolveTarget(targetMode);
        int amount = context.Evaluate(damage);
        return new PreparedBossEffect(
            $"{amount} Schaden für {targetMode.Describe(target)}.",
            context.Heroes.IsAutomatic || damage.IsRandom || targetMode == BossTargetMode.RandomPlayer,
            () => targetMode.ForEachTarget(context, target, player => context.Heroes.Damage(player, amount)),
            targetMode.GetTargets(context, target));
    }
}
