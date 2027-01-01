using System;
using UnityEngine;

// The boss carries out its planned attacks immediately instead of in the Attack phase.
[Serializable]
public class BossAttackNowEffect : BossEffect
{
    [Tooltip("The boss plans new attacks for the Attack phase.")]
    public bool plansNewAttacks;

    public override PreparedBossEffect Prepare(IBossEffectContext context) =>
        new PreparedBossEffect(plansNewAttacks ? Texts.Get("Der Boss greift sofort an und plant neue Angriffe.") : Texts.Get("Der Boss greift sofort an."),
            false, () => context.ExecutePlannedAttacks(plansNewAttacks));
}
