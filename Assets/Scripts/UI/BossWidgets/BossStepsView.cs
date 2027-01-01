using System.Collections.Generic;
using UnityEngine.UIElements;

public sealed class BossStepsView : BossWidgetView
{
    private readonly BossStepsWidget _widget;
    private readonly List<VisualElement> _steps = new List<VisualElement>();
    private readonly Label _number;

    public BossStepsView(BossStepsWidget widget) : base(widget)
    {
        _widget = widget;
        for (int i = 0; i < widget.steps; i++)
        {
            var step = new VisualElement { pickingMode = PickingMode.Ignore };
            step.AddToClassList("widget-step");
            Body.Add(step);
            _steps.Add(step);
        }
        _number = AddLabel(Body, "widget-number", string.Empty);
    }

    protected override void Show(IBossState state)
    {
        int value = _widget.GetValue(state);
        for (int i = 0; i < _steps.Count; i++)
            _steps[i].EnableInClassList("widget-step--reached", i < value);
        _number.text = value.ToString();
    }
}
