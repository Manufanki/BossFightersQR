using System;
using System.Collections.Generic;

// Which view draws which kind of display. A new kind needs one line here.
public static class BossWidgetViews
{
    private static readonly Dictionary<string, Func<BossWidget, BossWidgetView>> Kinds = new Dictionary<string, Func<BossWidget, BossWidgetView>>
    {
        ["bar"] = widget => new BossBarView((BossBarWidget)widget),
        ["steps"] = widget => new BossStepsView((BossStepsWidget)widget),
        ["parts"] = widget => new BossPartsView((BossPartsWidget)widget),
        ["countdown"] = widget => new BossCountdownView((BossCountdownWidget)widget)
    };

    public static BossWidgetView Create(BossWidget widget) => Kinds[widget.Kind](widget);
}
