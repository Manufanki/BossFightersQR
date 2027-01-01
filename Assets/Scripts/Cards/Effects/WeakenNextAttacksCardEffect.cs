using System;

// Lowers all boss attacks of the next round.
[Serializable]
public class WeakenNextAttacksCardEffect : CardEffect
{
    public int amount = 1;

    public override void Resolve(IEffectContext context)
    {
        context.Announce(Texts.Format($"In der nächsten Runde sinken alle Angriffe des Bosses um {amount}."),
            () => context.Boss.ReduceNextAttacks(amount));
    }
}
