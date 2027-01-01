using System;

public enum BossVariableChange { Add, Subtract, SetTo, Multiply, Divide, Toggle }

// Changes a variable. The following effects of the same ability already see the new value.
[Serializable]
public class BossVariableEffect : BossEffect
{
    public string variable;
    public BossVariableChange change;
    public BossEffectValue amount = new BossEffectValue { constant = 1 };

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        decimal value = change == BossVariableChange.Toggle ? 0 : amount.Calculate(context);
        BossVariableData data = context.Boss.Data.FindVariable(variable);
        decimal next = GetResult(context, value);
        context.ExpectVariable(variable, next);
        bool isVisible = context.Boss.IsVisibleVariable(variable);
        return new PreparedBossEffect(isVisible ? $"{variable}: {(data != null ? data.Describe(next) : GameText.GetNumber(next))}." : string.Empty,
            change != BossVariableChange.SetTo || amount.IsVariable, () => context.SetVariable(variable, next));
    }

    // The value the variable would have afterwards.
    public decimal GetResult(IBossState state, decimal value) =>
        BossController.FitVariable(state.Boss.Data.FindVariable(variable), Change(state.GetVariable(variable), value));

    private decimal Change(decimal now, decimal value)
    {
        switch (change)
        {
            case BossVariableChange.Add: return now + value;
            case BossVariableChange.Subtract: return now - value;
            case BossVariableChange.Multiply: return now * value;
            case BossVariableChange.Divide: return value == 0 ? now : now / value;
            case BossVariableChange.Toggle: return now == 0 ? 1 : 0;
            default: return value;
        }
    }

    public override void Check(BossNames names)
    {
        names.CheckVariable(variable);
        amount.Check(names);
    }
}
