using System;

// Fires when a shield with this mark breaks. Which shields carry marks is part of the shield
// rules of the boss or its form.
[Serializable]
public class BossMarkedShieldTrigger : BossTrigger
{
    public ShieldMark mark = ShieldMark.Poison;

    public override TriggerRepeat Repeat => TriggerRepeat.Always;
    public override BossSymbol Symbol => BossSymbol.Shield;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is ShieldBrokenEvent broken && broken.Mark == mark && mark != ShieldMark.None;
}
