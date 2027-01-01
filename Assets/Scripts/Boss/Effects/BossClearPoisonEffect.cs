using System;

// The boss gets rid of all its poison tokens.
[Serializable]
public class BossClearPoisonEffect : BossEffect
{
    public override PreparedBossEffect Prepare(IBossEffectContext context) =>
        new PreparedBossEffect(Texts.Get("Der Boss verliert alle Giftmarker."), false, context.Boss.ClearPoison);
}
