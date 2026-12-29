using System;
using UnityEngine;

// Fires once at the chosen phase entry, as soon as boss HP is at or below the threshold.
[Serializable]
public class BossHealthTrigger : BossTrigger
{
    [Tooltip("Triggers when boss HP is at or below this value.")]
    public int hpAtOrBelow = 25;
    public GamePhase phase = GamePhase.Status;

    public override TriggerRepeat Repeat => TriggerRepeat.OncePerFight;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is PhaseEnteredEvent entered && entered.Phase == phase && state.BossHP <= hpAtOrBelow;
}
