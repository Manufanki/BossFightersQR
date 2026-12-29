using System;
using System.Linq;
using UnityEngine;

// How many parts of the boss are present right now.
[Serializable]
public class BossPartCountCondition : BossCondition
{
    [Min(0)] public int atLeast;
    [Min(0)] public int atMost = 99;

    public override bool IsMet(IBossState state)
    {
        int count = state.Boss.PresentParts.Count();
        return count >= atLeast && count <= atMost;
    }
}
