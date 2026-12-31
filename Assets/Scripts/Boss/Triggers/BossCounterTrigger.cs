using System;

public enum BossCounterDirection { Rises, Falls }

// Fires when a counter reaches the value, from below or from above.
[Serializable]
public class BossCounterTrigger : BossTrigger
{
    public string counter;
    public BossCounterDirection direction;
    public int reaches = 3;

    public override TriggerRepeat Repeat => TriggerRepeat.Always;
    public override BossSymbol Symbol => BossSymbol.Time;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is CounterChangedEvent changed && changed.Counter == counter && HasReached(changed);

    private bool HasReached(CounterChangedEvent changed) => direction == BossCounterDirection.Rises
        ? changed.Before < reaches && changed.Now >= reaches
        : changed.Before > reaches && changed.Now <= reaches;

    public override void Check(BossNames names) => names.CheckCounter(counter);
}
