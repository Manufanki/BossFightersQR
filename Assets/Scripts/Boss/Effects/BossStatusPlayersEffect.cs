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
        int count = context.Evaluate(tokens);
        return new PreparedBossEffect(
            $"{GameText.GetTokens(count, statusEffect)} für {targetMode.Describe(target)}.",
            context.Heroes.IsAutomatic || tokens.IsRandom || targetMode == BossTargetMode.RandomPlayer,
            () => targetMode.ForEachTarget(context, target, player => context.Heroes.AddTokens(player, statusEffect, count)),
            targetMode.GetTargets(context, target));
    }
}
