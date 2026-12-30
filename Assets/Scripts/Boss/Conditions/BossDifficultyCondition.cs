using System;

// Only on the given difficulties, e.g. an additional ability for professionals.
[Serializable]
public class BossDifficultyCondition : BossCondition
{
    public Difficulty from = Difficulty.Professional;
    public Difficulty to = Difficulty.Insane;

    public override bool IsMet(IBossState state) => state.Boss.Difficulty >= from && state.Boss.Difficulty <= to;
}
