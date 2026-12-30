using System;
using UnityEngine;

// The health of the boss is in the given range, in percent of its maximum.
[Serializable]
public class BossHealthCondition : BossCondition
{
    [Range(0, 100)] public int fromPercent;
    [Range(0, 100)] public int toPercent = 50;

    public override bool IsMet(IBossState state)
    {
        int health = state.Boss.CurrentHP * 100;
        return health >= fromPercent * state.Boss.MaxHP && health <= toPercent * state.Boss.MaxHP;
    }
}
