using System;

// Deals typed damage, but only if a matching Attack was already played this round.
[Serializable]
public class SupportCardEffect : CardEffect
{
    public DamageType damageType;
    public EffectValue damage;

    public override void Resolve(IEffectContext context)
    {
        if (!context.WasAttackPlayedThisRound(damageType) && !HeroAbilities.CanSupportWithoutAttack(context.Player))
        {
            context.Report(Texts.Format($"Wirkt nur, wenn in dieser Runde schon ein {GameText.GetPrefix(damageType)}angriff gespielt wurde."));
            return;
        }

        int amount = context.Player.WeakenAttack(context.Evaluate(damage) + HeroAbilities.GetSupportBonus(context.Player, damageType));
        context.Announce(Texts.Format($"{context.Player.DisplayName}: {amount} {GameText.GetPrefix(damageType)}schaden als Unterstützung."),
            () => context.Boss.TakeDamage(amount, damageType, source: DamageSource.Support));
    }
}
