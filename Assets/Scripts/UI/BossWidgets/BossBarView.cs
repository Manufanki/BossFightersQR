public sealed class BossBarView : BossWidgetView
{
    private readonly BossBarWidget _widget;
    private readonly WidgetBar _bar = new WidgetBar();

    public BossBarView(BossBarWidget widget) : base(widget)
    {
        _widget = widget;
        Body.Add(_bar);
    }

    protected override void Show(IBossState state) => _bar.Show(_widget.GetValue(state), _widget.GetMax(state));
}
