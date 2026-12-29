using System;
using System.Linq;
using UnityEngine;

// How many shields of the boss still stand.
[Serializable]
public class BossShieldCondition : BossCondition
{
    [Range(0, 3)] public int atLeast = 1;
    [Range(0, 3)] public int atMost = 3;

    public override bool IsMet(IBossState state)
    {
        int standing = ShieldSet.AllTypes.Count(type => state.Boss.GetShield(type) > 0);
        return standing >= atLeast && standing <= atMost;
    }
}
