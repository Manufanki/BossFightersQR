using System;
using UnityEngine;

// Fires immediately whenever a single hit deals at least the threshold damage
// (hits only happen in the Action phase, so there is no phase setting).
[Serializable]
public class BossHitReactionTrigger : BossTrigger
{
    [Tooltip("Fires when a single hit deals at least this much damage.")]
    public int hitThreshold = 5;
    public bool oneShot;

    public override TriggerRepeat Repeat => oneShot ? TriggerRepeat.OncePerFight : TriggerRepeat.Always;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is BossHitEvent hit && hit.Damage >= hitThreshold;
}
