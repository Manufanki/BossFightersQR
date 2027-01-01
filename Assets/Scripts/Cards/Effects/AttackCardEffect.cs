using System;
using UnityEngine;

// Deals typed damage to the boss and enables Supports of the same type this round.
[Serializable]
public class AttackCardEffect : CardEffect
{
    public DamageType damageType;
    public EffectValue damage;
    [Tooltip("A shield this attack breaks does not cause its effect.")]
    public bool ignoresShieldEffect;

    public override void Resolve(IEffectContext context)
    {
        int boost = context.Player.ConsumePendingAttackBoost() + context.TakeBonus(CardKind.Attack, damageType);
        int amount = context.Player.WeakenAttack(context.Evaluate(damage) + boost, damageType.IsAttack());
        bool ignoreShield = ignoresShieldEffect || HeroAbilities.IgnoresShieldEffect(context.Player);
        string message = boost > 0
            ? Texts.Format($"{context.Player.DisplayName}: {amount} {GameText.GetPrefix(damageType)}schaden (davon {boost} durch Verstärkung).")
            : Texts.Format($"{context.Player.DisplayName}: {amount} {GameText.GetPrefix(damageType)}schaden.");

        context.Announce(message, () =>
        {
            int healthLost = context.Boss.TakeDamage(amount, damageType, ignoreShield);
            context.RegisterAttack(damageType, amount);
            HeroAbilities.AfterAttack(context, damageType, healthLost);
        });
    }
}
