using System;

// Hides something from the players or reveals it again.
[Serializable]
public class BossSecretEffect : BossEffect
{
    public BossSecret secret = BossSecret.AttackEffects;
    public bool reveals;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        string what = secret == BossSecret.Health ? "seine Leben" : secret == BossSecret.AttackEffects
            ? "die Zusatzeffekte seiner Angriffe" : "seine Leben und die Zusatzeffekte seiner Angriffe";
        return new PreparedBossEffect(reveals ? $"Ihr seht wieder {what}." : $"Der Boss verbirgt {what}.", false,
            () => context.Boss.SetSecret(secret, !reveals));
    }
}
