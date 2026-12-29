using System;
using UnityEngine;

// The four difficulty levels from the rulebook.
public enum Difficulty
{
    Beginner,
    Advanced,
    Professional,
    Insane
}

// Boss health per difficulty in percent of the value in BossData.
[Serializable]
public class DifficultyHealth
{
    [Min(1)] public int beginner = 80;
    [Min(1)] public int advanced = 100;
    [Min(1)] public int professional = 125;
    [Min(1)] public int insane = 150;

    public int GetPercent(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Beginner: return beginner;
            case Difficulty.Professional: return professional;
            case Difficulty.Insane: return insane;
            default: return advanced;
        }
    }

    // Rounded to the nearest whole number, halves up.
    public int Apply(int health, Difficulty difficulty) =>
        Math.Max(1, (health * GetPercent(difficulty) + 50) / 100);
}
