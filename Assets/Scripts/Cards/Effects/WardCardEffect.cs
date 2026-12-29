using System;

// The card stays beside the hero until they discard it to prevent something.
[Serializable]
public class WardCardEffect : CardEffect
{
    public Ward ward;

    public override void Resolve(IEffectContext context)
    {
        context.Report(ward == Ward.RecurringAbility
                ? "Lege diese Karte neben deine Heldenkarte. Trifft dich eine Zeit-Fähigkeit des Bosses, fragt die App, ob du sie einsetzt."
                : "Lege diese Karte neben deine Heldenkarte. Verliert ein Held Leben, darfst du sie ablegen, um es zu verhindern.",
            () => context.Player.AddWard(ward));
    }
}
