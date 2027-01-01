using UnityEngine.UIElements;

public sealed class BossCountdownView : BossWidgetView
{
    private readonly BossCountdownWidget _widget;
    private readonly Label _number;

    public BossCountdownView(BossCountdownWidget widget) : base(widget)
    {
        _widget = widget;
        _number = AddLabel(Body, "widget-number", string.Empty);
    }

    protected override void Show(IBossState state) => _number.text = _widget.GetValue(state).ToString();
}
