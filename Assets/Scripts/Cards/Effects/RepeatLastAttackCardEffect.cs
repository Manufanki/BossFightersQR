using System;

// Plays the last card with an attack once more.
[Serializable]
public class RepeatLastAttackCardEffect : CardEffect
{
    public override void Resolve(IEffectContext context)
    {
        context.Announce(Texts.Get("Die zuletzt gespielte Karte mit einem Angriff wird wiederholt."), () =>
        {
            if (!context.RepeatLastAttackCard())
                context.Report(Texts.Get("Es wurde noch keine Karte mit einem Angriff gespielt."));
        });
    }
}
