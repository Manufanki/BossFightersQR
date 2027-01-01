using System;

// Damages one boss shield chosen by clicking its icon in the UI. Optionally suppresses
// the boss reaction trigger that would normally fire if this strike destroys the shield.
[Serializable]
public class ShieldStrikeCardEffect : CardEffect
{
    public EffectValue damage;

    // When true, destroying the shield with this strike does not fire its shield trigger.
    public bool suppressShieldTrigger;

    // When > 0, the shield is armed: breaking it (with this strike or any later hit)
    // adds this many poison tokens to the boss, once.
    public EffectValue poisonOnBreak;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(damage);
        int poison = context.Evaluate(poisonOnBreak);

        context.ChooseShield(Texts.Format($"Wählt einen Schild des Bosses. Er sinkt um {amount}."), type =>
        {
            BossController boss = context.Boss;
            if (suppressShieldTrigger)
                boss.DisarmShieldTrigger(type);
            if (poison > 0)
                boss.ArmShieldBreakPoison(type, poison);

            boss.DamageShield(type, amount);
            context.Log($"Shield Strike: {type} shield reduced by {amount} to {boss.GetShield(type)}" +
                (suppressShieldTrigger ? " (trigger suppressed)" : string.Empty) +
                (poison > 0 ? $" (armed with {poison} poison on break)" : string.Empty) + ".");
        });
    }
}
