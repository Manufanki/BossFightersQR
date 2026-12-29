using System;

// Fires when a counter rises to the value or above it.
[Serializable]
public class BossCounterTrigger : BossTrigger
{
    public string counter;
    public int reaches = 3;

    public override TriggerRepeat Repeat => TriggerRepeat.Always;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is CounterChangedEvent changed && changed.Counter == counter && changed.Before < reaches && changed.Now >= reaches;

    public override void Check(BossNames names) => names.CheckCounter(counter);
}
