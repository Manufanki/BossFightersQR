using System;
using UnityEngine;

public enum BossPartMoment { Hit, Defeated }

// Fires when a part is hit or defeated.
[Serializable]
public class BossPartTrigger : BossTrigger
{
    public BossPartMoment moment = BossPartMoment.Defeated;
    [Tooltip("Empty: any part.")]
    public string part;

    public override TriggerRepeat Repeat => TriggerRepeat.Always;
    public override BossSymbol Symbol => BossSymbol.Reaction;

    public override bool Matches(BattleEvent battleEvent, BattleState state) => moment == BossPartMoment.Hit
        ? battleEvent is PartHitEvent hit && Fits(hit.Part)
        : battleEvent is PartDefeatedEvent defeated && Fits(defeated.Part);

    public override void Check(BossNames names)
    {
        if (!string.IsNullOrEmpty(part))
            names.CheckPart(part);
    }

    private bool Fits(string name) => string.IsNullOrEmpty(part) || part == name;
}
