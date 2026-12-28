using System;

// Deals typed damage to the boss and enables Supports of the same type this round.
[Serializable]
public class AttackCardEffect : CardEffect
{
    public DamageType damageType;
    public EffectValue damage;

    public override void Resolve(IEffectContext context)
    {
        int boost = context.Player.ConsumePendingAttackBoost();
        int amount = context.Evaluate(damage) + boost;
        string message = boost > 0
            ? $"Player {context.Player.PlayerNumber} used a boosted {damageType} attack for {amount} damage (+{boost} boost)."
            : $"Player {context.Player.PlayerNumber} used a {damageType} attack for {amount} damage.";

        context.Report(message, () =>
        {
            context.Boss.TakeDamage(amount, damageType);
            context.RegisterAttack(damageType, amount);
        });
    }
}
