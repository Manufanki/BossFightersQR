using System;

// Adds poison tokens to the boss (they tick HP each Status phase).
[Serializable]
public class BossPoisonEffect : BossEffect
{
    public BossEffectValue tokens;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int count = context.Evaluate(tokens);
        return new PreparedBossEffect(Texts.Format($"Der Boss erhält {GameText.GetTokens(count, StatusEffectType.Poison)}."), tokens.IsVariable,
            () => context.Boss.AddPoisonTokens(count));
    }

    public override void Check(BossNames names) => tokens.Check(names);
}
