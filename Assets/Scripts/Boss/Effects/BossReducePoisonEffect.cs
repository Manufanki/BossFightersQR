using System;

// The boss gets rid of some of its poison tokens, e.g. because it is resistant.
[Serializable]
public class BossReducePoisonEffect : BossEffect
{
    public BossEffectValue tokens = new BossEffectValue { constant = 1 };

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int count = context.Evaluate(tokens);
        return new PreparedBossEffect(Texts.Format($"Der Boss verliert {GameText.GetTokens(count, StatusEffectType.Poison)}."), tokens.IsVariable,
            () => context.Boss.ReducePoison(count));
    }

    public override void Check(BossNames names) => tokens.Check(names);
}
