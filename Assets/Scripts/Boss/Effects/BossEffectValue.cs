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

    public override string ToString()
    {
        switch (mode)
        {
            case Mode.CurrentRound: return "current round";
            case Mode.PlayerCount: return "player count";
            case Mode.MissingBossHP: return "missing boss HP";
            case Mode.RandomRange: return $"{min}-{max}";
            case Mode.Constant:
            default:
                return constant.ToString();
        }
    }
}
