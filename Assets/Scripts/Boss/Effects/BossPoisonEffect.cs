using System;

// Adds poison tokens to the boss (they tick HP each Status phase).
[Serializable]
public class BossPoisonEffect : BossEffect
{
    public BossEffectValue tokens;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int count = context.Evaluate(tokens);
        return new PreparedBossEffect($"Boss gains {count} poison token(s).", tokens.IsRandom,
            () => context.Boss.AddPoisonTokens(count));
    }
}
