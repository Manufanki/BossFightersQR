using System;

// Hides something from the players or reveals it again.
[Serializable]
public class BossSecretEffect : BossEffect
{
    public BossSecret secret = BossSecret.AttackEffects;
    public bool reveals;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        string what = secret == BossSecret.Health ? Texts.Get("seine Leben") : secret == BossSecret.AttackEffects
            ? Texts.Get("die Zusatzeffekte seiner Angriffe") : Texts.Get("seine Leben und die Zusatzeffekte seiner Angriffe");
        return new PreparedBossEffect(reveals ? Texts.Format($"Ihr seht wieder {what}.") : Texts.Format($"Der Boss verbirgt {what}."), false,
            () => context.Boss.SetSecret(secret, !reveals));
    }
}
