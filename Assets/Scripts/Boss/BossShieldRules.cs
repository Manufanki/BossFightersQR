using System;
using System.Collections.Generic;
using UnityEngine;

// How the shields differ from round to round.
[Serializable]
public class BossShieldRules
{
    [Tooltip("The shields change with the size of the group like the health of the boss.")]
    public bool scalesWithHeroes;
    [Tooltip("Every shield starts this much higher in each further round.")]
    public int growthPerRound;
    [Tooltip("Every shield is up to this much higher or lower, rolled each round.")]
    [Min(0)] public int variation;
    [Tooltip("How many shields carry a mark each round.")]
    [Range(0, 3)] public int markedShields;
    [Tooltip("The marks to draw from. What they do is defined by Marked Shield triggers.")]
    public List<ShieldMark> marks = new List<ShieldMark>();

    public int Roll(int startingValue, int round, IRandom random)
    {
        if (startingValue <= 0)
            return startingValue;

        int roll = variation > 0 ? random.Range(-variation, variation + 1) : 0;
        return Math.Max(0, startingValue + growthPerRound * (round - 1) + roll);
    }
}
