using System;
using System.Collections.Generic;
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
        IReadOnlyList<Player> targets = context.GetTargets(targetMode).Players;
        bool isPlanned = targets.Count == 1 && context.Boss.GetPlannedAttack(targets[0]) != null;
        return Prepare(context, who => !isPlanned ? Texts.Format($"Der Boss plant einen Angriff gegen {who}.")
                : amount > 0 ? Texts.Format($"Der geplante Angriff steigt um {amount} für {who}.") : Texts.Format($"Der Angriff bleibt geplant für {who}."),
            true, player => context.Boss.Threaten(player, amount));
    }

    public override void Check(BossNames names) => increase.Check(names);
}
