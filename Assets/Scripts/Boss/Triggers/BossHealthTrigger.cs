using System;
using UnityEngine;

public enum HealthUnit { Points, Percent }

// Fires once as soon as boss HP is at or below the threshold: at the chosen phase entry, or in
// the moment the health falls.
[Serializable]
public class BossHealthTrigger : BossTrigger
{
    [Tooltip("Triggers when boss HP is at or below this value.")]
    public int hpAtOrBelow = 25;
    public HealthUnit unit = HealthUnit.Points;
    [Tooltip("Does not wait for the phase.")]
    public bool immediately;
    public GamePhase phase = GamePhase.Status;

    public override TriggerRepeat Repeat => TriggerRepeat.OncePerFight;
    public override BossSymbol Symbol => BossSymbol.Health;

    public override bool Matches(BattleEvent battleEvent, BattleState state) => IsRightMoment(battleEvent, state) && IsLowEnough(state);

    private bool IsRightMoment(BattleEvent battleEvent, BattleState state) => immediately
        ? battleEvent is BossHealthChangedEvent && state.BossHP > 0
        : battleEvent is PhaseEnteredEvent entered && entered.Phase == phase;

    private bool IsLowEnough(BattleState state) => unit == HealthUnit.Percent
        ? state.BossHP * 100 <= hpAtOrBelow * state.BossMaxHP
        : state.BossHP <= hpAtOrBelow;
}
