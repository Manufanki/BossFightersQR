using System;
using System.Collections.Generic;
using UnityEngine;

// A row of steps that light up one by one, e.g. a charge. Above the last step, only the number
// goes on rising.
[Serializable]
public class BossStepsWidget : BossValueWidget
{
    public const int MostSteps = 12;
    private static readonly BossWidgetSlot[] Places = { BossWidgetSlot.BelowName };

    [Range(1, MostSteps)] public int steps = 6;

    public override string Kind => "steps";
    public override IReadOnlyList<BossWidgetSlot> Slots => Places;

    public override void Check(BossNames names)
    {
        base.Check(names);
        if (steps < 1 || steps > MostSteps)
            names.Report(names.Owner, Texts.Format($"Eine Stufenleiste hat 1 bis {MostSteps} Stufen."));
    }
}
