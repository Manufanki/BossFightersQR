using System;

// Fires for every hero who loses health through a planned attack of the boss.
[Serializable]
public class BossHeroHurtTrigger : BossTrigger
{
    public override TriggerRepeat Repeat => TriggerRepeat.Always;
    public override BossSymbol Symbol => BossSymbol.Attack;

    public override bool Matches(BattleEvent battleEvent, BattleState state) => battleEvent is HeroHurtEvent;
}
