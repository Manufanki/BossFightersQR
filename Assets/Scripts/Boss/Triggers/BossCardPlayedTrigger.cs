using System;
using System.Linq;
using UnityEngine;

// Fires after a hero played a card or used an item of the given kind.
[Serializable]
public class BossCardPlayedTrigger : BossTrigger
{
    public BossCardKind kind = BossCardKind.Attack;
    [Tooltip("Only for attacks and supports. None: every type.")]
    public DamageType damageType = DamageType.None;
    [Tooltip("Fires from this many matching cards of the same hero in one round.")]
    [Min(1)] public int fromCount = 1;
    [Tooltip("The last matching card that fires it. 0 = no limit.")]
    [Min(0)] public int toCount;

    public override TriggerRepeat Repeat => TriggerRepeat.Always;
    public override BossSymbol Symbol => BossSymbol.Reaction;

    public override bool Matches(BattleEvent battleEvent, BattleState state)
    {
        if (!(battleEvent is CardPlayedEvent played) || !kind.Fits(played.Card, damageType))
            return false;

        int count = played.Hero != null ? played.Hero.PlayedCards.Count(card => kind.Fits(card, damageType)) : 1;
        return count >= fromCount && (toCount == 0 || count <= toCount);
    }
}
