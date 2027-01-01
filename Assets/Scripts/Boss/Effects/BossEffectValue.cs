using System;
using System.Linq;
using UnityEngine;

// A number of a boss effect: a source, multiplied and shifted. A plain constant needs nothing
// but the constant.
[Serializable]
public struct BossEffectValue
{
    // Assets store the numbers, so new sources go to the end.
    public enum Mode
    {
        Constant,
        CurrentRound,
        RandomRange,
        PlayerCount,
        MissingBossHP,
        BossHP,
        Counter,
        PartHealth,
        PresentParts,
        RemainingShields,
        StandingShields,
        BossPoison,
        MarkedShields
    }

    // True if the result cannot be known before evaluating.
    public bool IsRandom => mode == Mode.RandomRange;

    // True if the value says something the players cannot read in a fixed text.
    public bool IsVariable => mode != Mode.Constant;

    public bool UsesName => mode == Mode.Counter || mode == Mode.PartHealth;

    public Mode mode;
    public int constant;
    public int min;
    public int max;
    [Tooltip("The name of the counter or the part. Empty for a part: all present parts together.")]
    public string name;
    [Tooltip("Only used by Marked Shields: the standing shields with this mark.")]
    public ShieldMark mark;
    [Tooltip("0 counts as 1.")]
    public int multiplier;
    public int bonus;
    [Tooltip("Added for each difficulty above Advanced, subtracted below.")]
    public int perDifficulty;

    public int Evaluate(IBossState state)
    {
        int value = GetSource(state) * (multiplier == 0 ? 1 : multiplier) + bonus;
        return value + perDifficulty * (state.Boss.Difficulty - Difficulty.Advanced);
    }

    private int GetSource(IBossState state)
    {
        BossController boss = state.Boss;
        switch (mode)
        {
            case Mode.CurrentRound: return state.Round;
            case Mode.PlayerCount: return state.Heroes.Players.Count;
            case Mode.MissingBossHP: return Math.Max(0, boss.MaxHP - boss.CurrentHP);
            case Mode.RandomRange: return state.Random.Range(min, max + 1);
            case Mode.BossHP: return boss.CurrentHP;
            case Mode.Counter: return boss.GetCounter(name);
            case Mode.PartHealth:
                return string.IsNullOrEmpty(name) ? boss.PresentParts.Sum(part => part.Health) : boss.GetPart(name)?.Health ?? 0;
            case Mode.PresentParts: return boss.PresentParts.Count();
            case Mode.RemainingShields: return ShieldSet.AllTypes.Sum(boss.GetShield);
            case Mode.StandingShields: return ShieldSet.AllTypes.Count(type => boss.GetShield(type) > 0);
            case Mode.BossPoison: return boss.PoisonTokens;
            case Mode.MarkedShields:
                ShieldMark wanted = mark;
                return ShieldSet.AllTypes.Count(type => boss.GetShield(type) > 0 && boss.GetShieldMark(type) == wanted);
            default: return constant;
        }
    }

    public void Check(BossNames names)
    {
        if (mode == Mode.Counter)
            names.CheckCounter(name);
        else if (mode == Mode.PartHealth && !string.IsNullOrEmpty(name))
            names.CheckPart(name);
    }
}
