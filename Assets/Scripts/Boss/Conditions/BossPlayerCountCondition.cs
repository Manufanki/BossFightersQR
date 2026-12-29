using System;
using UnityEngine;

// Only for groups of a certain size.
[Serializable]
public class BossPlayerCountCondition : BossCondition
{
    [Range(1, 4)] public int atLeast = 1;
    [Range(1, 4)] public int atMost = 4;

    public override bool IsMet(IBossState state) =>
        state.Heroes.Players.Count >= atLeast && state.Heroes.Players.Count <= atMost;
}
