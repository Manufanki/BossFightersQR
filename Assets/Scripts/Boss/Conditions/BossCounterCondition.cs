using System;

// A counter has at least and at most the given value.
[Serializable]
public class BossCounterCondition : BossCondition
{
    public string counter;
    public int atLeast = 1;
    public int atMost = 999;

    public override bool IsMet(IBossState state)
    {
        int value = state.Boss.GetCounter(counter);
        return value >= atLeast && value <= atMost;
    }

    public override void Check(BossNames names) => names.CheckCounter(counter);
}
