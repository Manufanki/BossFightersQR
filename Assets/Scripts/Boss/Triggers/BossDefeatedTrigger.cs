using System;

// Fires once when the boss has no health left. If the effects give it new health, the fight
// goes on; otherwise it is won.
[Serializable]
public class BossDefeatedTrigger : BossTrigger
{
    public override TriggerRepeat Repeat => TriggerRepeat.OncePerFight;
    public override BossSymbol Symbol => BossSymbol.Health;

    public override bool Matches(BattleEvent battleEvent, BattleState state) => battleEvent is BossDefeatedEvent;
}
