using System;
using UnityEngine;

// The boss plans an attack against a hero in the middle of the round.
[Serializable]
public class BossThreatenEffect : BossHeroEffect
{
    [Tooltip("If the hero is already attacked, that attack rises by this much instead.")]
    public BossEffectValue increase;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int amount = context.Evaluate(increase);
        return Prepare(context, who => amount > 0 ? $"Neuer Angriff für {who}, oder +{amount} auf den geplanten." : $"Neuer Angriff für {who}.",
            increase.IsVariable, player => context.Boss.Threaten(player, amount));
    }

    public override void Check(BossNames names) => increase.Check(names);
}
