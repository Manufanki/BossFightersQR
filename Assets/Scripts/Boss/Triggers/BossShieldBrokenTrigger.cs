using System;

// Fires the moment the chosen shield is destroyed. A shield destroyed with a suppressed
// trigger (Shield Strike) raises no event, so this trigger does not fire.
[Serializable]
public class BossShieldBrokenTrigger : BossTrigger
{
    public ShieldType shieldType = ShieldType.Melee;

    public override TriggerRepeat Repeat => TriggerRepeat.OncePerShieldRefill;
    public override BossSymbol Symbol => BossSymbol.Shield;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is ShieldBrokenEvent broken && broken.Shield == shieldType;
}
