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
            context.Report($"A {damageType} attack must be played earlier this round.");
            return;
        }

        int amount = context.Evaluate(damage);
        context.Report($"Player {context.Player.PlayerNumber} used a {damageType} support for {amount} damage.",
            () => context.Boss.TakeDamage(amount, damageType));
    }
}
