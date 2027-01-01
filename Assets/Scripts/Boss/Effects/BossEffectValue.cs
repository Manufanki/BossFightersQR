using System;
using System.Linq;
using UnityEngine;

public enum BossOperation { None, Plus, Minus, Times, DividedBy }
public enum BossRounding { Down, Up, Nearest }

// A number of a boss effect: one source, or two sources and what to do with them. A plain
// constant needs nothing but the constant.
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
        Variable,
        PartHealth,
        PresentParts,
        RemainingShields,
        StandingShields,
        BossPoison,
        MarkedShields
    }

    public Mode mode;
    public float constant;
    public int min;
    public int max;
    [Tooltip("The name of the variable or the part. Empty for a part: all present parts together.")]
    public string name;
    [Tooltip("Only used by Marked Shields: the standing shields with this mark.")]
    public ShieldMark mark;
    [Tooltip("Calculates with a second number.")]
    public BossOperation operation;
    public BossValueSource second;
    public int bonus;
    [Tooltip("Added for each difficulty above Advanced, subtracted below.")]
    public int perDifficulty;
    [Tooltip("Health, damage and tokens are whole numbers.")]
    public BossRounding rounding;

    public BossValueSource First => new BossValueSource { mode = mode, constant = constant, min = min, max = max, name = name, mark = mark };

    // True if it is nothing but a number.
    public bool IsPlain => mode == Mode.Constant && operation == BossOperation.None && bonus == 0 && perDifficulty == 0;

    // True if the result cannot be known before evaluating.
    public bool IsRandom => mode == Mode.RandomRange || operation != BossOperation.None && second.mode == Mode.RandomRange;

    // True if the value says something the players cannot read in a fixed text.
    public bool IsVariable => mode != Mode.Constant || operation != BossOperation.None && second.mode != Mode.Constant;

    public bool Uses(Mode source, string sourceName) => mode == source && name == sourceName
        || operation != BossOperation.None && second.mode == source && second.name == sourceName;

    // The whole number that health, tokens, shields and cards need.
    public int Evaluate(IBossState state) => Round(Calculate(state));

    public int Round(decimal value)
    {
        switch (rounding)
        {
            case BossRounding.Up: return (int)Math.Ceiling(value);
            case BossRounding.Nearest: return (int)Math.Round(value, MidpointRounding.AwayFromZero);
            default: return (int)Math.Floor(value);
        }
    }

    // For variables and comparisons, which also know decimals.
    public decimal Calculate(IBossState state) =>
        BossNumber.Limit(Combine(First.Get(state), operation == BossOperation.None ? 0 : second.Get(state))
            + bonus + perDifficulty * (state.Boss.Difficulty - Difficulty.Advanced));

    public decimal Combine(decimal left, decimal right)
    {
        switch (operation)
        {
            case BossOperation.Plus: return left + right;
            case BossOperation.Minus: return left - right;
            case BossOperation.Times: return left * right;
            case BossOperation.DividedBy: return right == 0 ? 0 : left / right;
            default: return left;
        }
    }

    public void Check(BossNames names)
    {
        First.Check(names);
        if (operation != BossOperation.None)
            second.Check(names);
    }
}

// Where a number comes from.
[Serializable]
public struct BossValueSource
{
    public BossEffectValue.Mode mode;
    public float constant;
    public int min;
    public int max;
    public string name;
    public ShieldMark mark;

    public decimal Get(IBossState state)
    {
        BossController boss = state.Boss;
        switch (mode)
        {
            case BossEffectValue.Mode.CurrentRound: return state.Round;
            case BossEffectValue.Mode.PlayerCount: return state.Heroes.Players.Count;
            case BossEffectValue.Mode.MissingBossHP: return Math.Max(0, boss.MaxHP - boss.CurrentHP);
            case BossEffectValue.Mode.RandomRange: return state.Random.Range(Math.Min(min, max), Math.Max(min, max) + 1);
            case BossEffectValue.Mode.BossHP: return boss.CurrentHP;
            case BossEffectValue.Mode.Variable: return state.GetVariable(name);
            case BossEffectValue.Mode.PartHealth:
                return string.IsNullOrEmpty(name) ? boss.PresentParts.Sum(part => part.Health) : boss.GetPart(name)?.Health ?? 0;
            case BossEffectValue.Mode.PresentParts: return boss.PresentParts.Count();
            case BossEffectValue.Mode.RemainingShields: return ShieldSet.AllTypes.Sum(boss.GetShield);
            case BossEffectValue.Mode.StandingShields: return ShieldSet.AllTypes.Count(type => boss.GetShield(type) > 0);
            case BossEffectValue.Mode.BossPoison: return boss.PoisonTokens;
            case BossEffectValue.Mode.MarkedShields:
                ShieldMark wanted = mark;
                return ShieldSet.AllTypes.Count(type => boss.GetShield(type) > 0 && boss.GetShieldMark(type) == wanted);
            default: return BossNumber.From(constant);
        }
    }

    public void Check(BossNames names)
    {
        if (mode == BossEffectValue.Mode.Variable)
            names.CheckVariable(name);
        else if (mode == BossEffectValue.Mode.PartHealth && !string.IsNullOrEmpty(name))
            names.CheckPart(name);
    }
}
