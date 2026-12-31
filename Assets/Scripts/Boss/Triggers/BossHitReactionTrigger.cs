using System;
using UnityEngine;

// Fires immediately whenever a single hit deals at least the threshold damage
// (hits only happen in the Action phase, so there is no phase setting).
[Serializable]
public class BossHitReactionTrigger : BossTrigger
{
    [Tooltip("Fires when a single hit deals at least this much damage.")]
    public int hitThreshold = 5;
    [Tooltip("None: every type of damage.")]
    public DamageType damageType = DamageType.None;
    public bool oneShot;

    public override TriggerRepeat Repeat => oneShot ? TriggerRepeat.OncePerFight : TriggerRepeat.Always;
    public override BossSymbol Symbol => BossSymbol.Reaction;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is BossHitEvent hit && hit.Damage >= hitThreshold && (damageType == DamageType.None || hit.Type == damageType);
}
