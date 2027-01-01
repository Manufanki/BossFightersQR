using System;

public enum BossComparison { Equal, NotEqual, Greater, AtLeast, Less, AtMost, Between }

// Compares two numbers of the fight, mostly a variable with a fixed number. For a variable with
// Yes or No, Yes is 1 and No is 0.
[Serializable]
public class BossCompareCondition : BossCondition
{
    public BossEffectValue value = new BossEffectValue { mode = BossEffectValue.Mode.Variable };
    public BossComparison comparison = BossComparison.AtLeast;
    public BossEffectValue other = new BossEffectValue { constant = 1 };
    public BossEffectValue upTo = new BossEffectValue { constant = 3 };

    public override bool IsMet(IBossState state)
    {
        decimal left = value.Calculate(state);
        decimal right = other.Calculate(state);
        switch (comparison)
        {
            case BossComparison.Equal: return left == right;
            case BossComparison.NotEqual: return left != right;
            case BossComparison.Greater: return left > right;
            case BossComparison.AtLeast: return left >= right;
            case BossComparison.Less: return left < right;
            case BossComparison.AtMost: return left <= right;
            default: return left >= right && left <= upTo.Calculate(state);
        }
    }

    public override bool IsRandom => value.IsRandom || other.IsRandom || comparison == BossComparison.Between && upTo.IsRandom;

    public override void Check(BossNames names)
    {
        value.Check(names);
        other.Check(names);
        if (comparison == BossComparison.Between)
            upTo.Check(names);
    }
}
