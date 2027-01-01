using System;

// Boosts the next attack effect the same player resolves by a configurable amount.
[Serializable]
public class AttackBoostCardEffect : CardEffect
{
    public EffectValue boost;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(boost);
        context.Announce(Texts.Format($"{context.Player.DisplayName}: Dein nächster Angriff macht {amount} Schaden mehr."),
            () => context.Player.AddPendingAttackBoost(amount));
    }
}
