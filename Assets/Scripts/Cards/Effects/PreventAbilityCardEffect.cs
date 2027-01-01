using System;

// The next recurring ability of the boss does not happen.
[Serializable]
public class PreventAbilityCardEffect : CardEffect
{
    public override void Resolve(IEffectContext context)
    {
        context.Report(Texts.Get("Die nächste Zeit-Fähigkeit des Bosses wird verhindert. Entfernt diese Karte für den restlichen Bosskampf aus dem Spiel."),
            context.PreventNextRecurringAbility);
    }
}
