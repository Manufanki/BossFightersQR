using System;

// Another guard defends the boss.
[Serializable]
public class BossChangeGuardEffect : BossEffect
{
    public override PreparedBossEffect Prepare(IBossEffectContext context) =>
        new PreparedBossEffect(Texts.Get("Ein anderer Körperteil verteidigt den Boss."), false, context.Boss.ChangeGuard);
}
