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
        return new PreparedBossEffect(
            $"{context.Evaluate(damage)} damage to {targetMode.Describe(target)}.",
            damage.IsRandom || targetMode == BossTargetMode.RandomPlayer);
    }
}
