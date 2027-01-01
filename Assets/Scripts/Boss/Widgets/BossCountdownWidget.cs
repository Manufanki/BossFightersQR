using System;
using System.Collections.Generic;

// A single number in a corner, e.g. how many rounds are left.
[Serializable]
public class BossCountdownWidget : BossValueWidget
{
    private static readonly BossWidgetSlot[] Places = { BossWidgetSlot.Corner };

    public BossCountdownWidget() => slot = BossWidgetSlot.Corner;

    public override string Kind => "countdown";
    public override IReadOnlyList<BossWidgetSlot> Slots => Places;
}
