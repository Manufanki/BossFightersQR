using System;
using UnityEngine;

// Rolled every time the trigger could fire.
[Serializable]
public class BossChanceCondition : BossCondition
{
    [Range(0, 100)] public int percent = 50;

    public override bool IsRandom => true;
    public override bool IsMet(IBossState state) => state.Random.Range(0, 100) < percent;
}
