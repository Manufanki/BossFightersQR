using System;

// Deals typed damage, but only if a matching Attack was already played this round.
[Serializable]
public class SupportCardEffect : CardEffect
{
    public DamageType damageType;
    public EffectValue damage;

    public override void Resolve(IEffectContext context)
    {
        if (!context.WasAttackPlayedThisRound(damageType))
        {
            context.Report($"Wirkt nur, wenn in dieser Runde schon ein {GameText.GetPrefix(damageType)}angriff gespielt wurde.");
            return;
        }

        int amount = context.Evaluate(damage);
        context.Report($"{context.Player.DisplayName}: {amount} {GameText.GetPrefix(damageType)}schaden als Unterstützung.",
            () => context.Boss.TakeDamage(amount, damageType));
    }
}
