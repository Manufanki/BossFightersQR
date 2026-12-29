using System;

// A dynamic or constant numeric value evaluated specifically for boss effects.
[Serializable]
public struct BossEffectValue
{
    public enum Mode
    {
        Constant,
        CurrentRound,
        RandomRange,
        PlayerCount,
        MissingBossHP
    }

    // True if the result cannot be known before evaluating.
    public bool IsRandom => mode == Mode.RandomRange;

    public Mode mode;
    public int constant;
    public int min;
    public int max;

    public int Evaluate(int currentRound, int playerCount, int missingBossHP, IRandom random)
    {
        switch (mode)
        {
            case Mode.CurrentRound:
                return currentRound;
            case Mode.PlayerCount:
                return playerCount;
            case Mode.MissingBossHP:
                return missingBossHP;
            case Mode.RandomRange:
                return random.Range(min, max + 1);
            case Mode.Constant:
            default:
                return constant;
        }
    }
}
