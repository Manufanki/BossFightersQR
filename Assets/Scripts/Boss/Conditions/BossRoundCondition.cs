using System;
using UnityEngine;

// Certain rounds, also in a cycle: with a cycle of 3, position 2 stands for rounds 2, 5, 8 ...
[Serializable]
public class BossRoundCondition : BossCondition
{
    [Min(1)] public int from = 1;
    [Tooltip("0 = until the end of the fight.")]
    [Min(0)] public int to;
    [Tooltip("1 = every round.")]
    [Min(1)] public int cycle = 1;
    [Min(1)] public int position = 1;

    public override bool IsMet(IBossState state) => state.Round >= from && (to == 0 || state.Round <= to)
        && (state.Round - position) % Math.Max(1, cycle) == 0;
}
