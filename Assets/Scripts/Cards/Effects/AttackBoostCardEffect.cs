using System;

// Boosts the next attack effect the same player resolves by a configurable amount.
[Serializable]
public class AttackBoostCardEffect : CardEffect
{
    public EffectValue boost;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(boost);
        context.Report($"Player {context.Player.PlayerNumber}'s next attack is boosted by {amount}.",
            () => context.Player.AddPendingAttackBoost(amount));
    }
}
