using System;
using UnityEngine;

// Assets store the numbers, so new kinds go to the end.
public enum BossVariableType { Whole, Decimal, YesNo }
public enum BossVariableReset { Never, EveryRound }

// Something the boss remembers during the fight. Abilities change it, conditions ask for it and
// every number of an effect can use it. Yes and No are 1 and 0.
[Serializable]
public class BossVariableData
{
    public string name;
    public BossVariableType type;
    public float start;
    [Tooltip("The variable never leaves the range from min to max.")]
    public bool hasLimits;
    public float min;
    public float max = 10;
    public BossVariableReset reset;
    [Tooltip("The players do not see it, unless a display shows it.")]
    public bool isHidden;

    public decimal Start => Fit(BossNumber.From(start));

    // What is left of a value once it is stored.
    public decimal Fit(decimal value)
    {
        if (type == BossVariableType.YesNo)
            return value != 0 ? 1 : 0;
        if (hasLimits)
            value = Math.Max(BossNumber.From(min), Math.Min(BossNumber.From(max), value));
        return type == BossVariableType.Whole ? Math.Floor(value) : BossNumber.Limit(value);
    }

    public string Describe(decimal value) =>
        type == BossVariableType.YesNo ? value != 0 ? Texts.Get("Ja") : Texts.Get("Nein") : GameText.GetNumber(value);
}

// The numbers of variables have two decimals. Online every device calculates the fight on its
// own, so they are decimals: unlike floats, they give the same result everywhere.
public static class BossNumber
{
    public const int Most = 1000000;

    public static decimal From(float value) => float.IsNaN(value) ? 0 : Limit((decimal)Math.Max(-Most, Math.Min(Most, value)));

    public static decimal Limit(decimal value) => Math.Round(Math.Max(-Most, Math.Min(Most, value)), 2, MidpointRounding.AwayFromZero);
}
