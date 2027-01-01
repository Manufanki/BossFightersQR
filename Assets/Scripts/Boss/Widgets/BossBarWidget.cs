using System;
using System.Collections.Generic;
using UnityEngine;

// A bar that fills and empties, e.g. how long a dragon stays in the air.
[Serializable]
public class BossBarWidget : BossValueWidget
{
    private static readonly BossWidgetSlot[] Places = { BossWidgetSlot.BelowName };

    [Tooltip("The value of a full bar. 0: the full health of the part, only for the health of a part.")]
    [Min(0)] public int max;

    public override string Kind => "bar";
    public override IReadOnlyList<BossWidgetSlot> Slots => Places;

    public int GetMax(IBossState state)
    {
        int full = max > 0 || value.mode != BossEffectValue.Mode.PartHealth ? max : state.Boss.GetPart(value.name)?.MaxHealth ?? 0;
        return Math.Max(1, full);
    }

    public override void Check(BossNames names)
    {
        base.Check(names);
        if (max <= 0 && (value.mode != BossEffectValue.Mode.PartHealth || string.IsNullOrEmpty(value.name)))
            names.Report(names.Owner, Texts.Get("Dem Balken fehlt ein Höchstwert."));
    }
}
