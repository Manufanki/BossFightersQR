using System;

// Every poison token of the boss deals more damage for the rest of the fight.
[Serializable]
public class PoisonBoostCardEffect : CardEffect
{
    public int damagePerToken = 1;

    public override void Resolve(IEffectContext context)
    {
        context.Report(Texts.Format($"Der Boss verliert ab sofort für jeden Giftmarker {damagePerToken} Leben mehr. Entfernt diese Karte für den restlichen Bosskampf aus dem Spiel."),
            () => context.Boss.AddPoisonDamage(damagePerToken));
    }
}
