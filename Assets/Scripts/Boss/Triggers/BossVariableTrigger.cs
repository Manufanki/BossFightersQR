using System;

public enum BossVariableDirection { Rises, Falls, Changes }

// Fires when a variable reaches the value, from below or from above. Yes counts as 1, No as 0.
[Serializable]
public class BossVariableTrigger : BossTrigger
{
    public string variable;
    public BossVariableDirection direction;
    public float reaches = 3;

    public override TriggerRepeat Repeat => TriggerRepeat.Always;
    public override BossSymbol Symbol => BossSymbol.Time;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is VariableChangedEvent changed && changed.Variable == variable && HasReached(changed);

    private bool HasReached(VariableChangedEvent changed)
    {
        decimal goal = BossNumber.From(reaches);
        switch (direction)
        {
            case BossVariableDirection.Rises: return changed.Before < goal && changed.Now >= goal;
            case BossVariableDirection.Falls: return changed.Before > goal && changed.Now <= goal;
            default: return true;
        }
    }

    public override void Check(BossNames names) => names.CheckVariable(variable);
}
