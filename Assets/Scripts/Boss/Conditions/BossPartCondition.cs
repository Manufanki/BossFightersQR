using System;

// A part still stands, or it is defeated.
[Serializable]
public class BossPartCondition : BossCondition
{
    public string part;
    public bool isDefeated;

    public override bool IsMet(IBossState state)
    {
        BossPart found = state.Boss.GetPart(part);
        return found != null && found.IsDefeated == isDefeated;
    }

    public override void Check(BossNames names) => names.CheckPart(part);
}
