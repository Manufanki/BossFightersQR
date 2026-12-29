using System;

// Gives status effect points to players (all players, the currently active player, or a random player).
[Serializable]
public class BossStatusPlayersEffect : BossEffect
{
    public BossTargetMode targetMode = BossTargetMode.AllPlayers;
    public StatusEffectType statusEffect;
    public BossEffectValue tokens;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        Player target = context.ResolveTarget(targetMode);
        return new PreparedBossEffect(
            $"{context.Evaluate(tokens)} {statusEffect} token(s) to {targetMode.Describe(target)}.",
            tokens.IsRandom || targetMode == BossTargetMode.RandomPlayer);
    }
}
