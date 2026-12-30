using System;

// The hero who caused the ability has the mark of the boss, or somebody else has it.
[Serializable]
public class BossActiveHeroMarkedCondition : BossCondition
{
    public bool isNot;

    public override bool IsMet(IBossState state) =>
        (state.ActiveHero != null && state.ActiveHero == state.Boss.MarkedHero) != isNot;
}
