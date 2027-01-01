using UnityEngine.UIElements;

// Draws one display of the boss. The kinds are listed in BossWidgetViews. Needs nothing but the
// state it shows, so an editor can use it for a preview.
public abstract class BossWidgetView
{
    private readonly BossWidget _widget;
    private readonly Label _hint;

    public VisualElement Root { get; } = new VisualElement { pickingMode = PickingMode.Ignore };
    // For the contents of the kind, between title and hint.
    protected VisualElement Body { get; } = new VisualElement { pickingMode = PickingMode.Ignore };

    protected BossWidgetView(BossWidget widget)
    {
        _widget = widget;
        Root.name = $"boss-widget-{widget.Kind}";
        Root.AddToClassList("boss-widget");
        Root.AddToClassList($"boss-widget--{widget.Kind}");
        Root.AddToClassList($"widget-color--{widget.color.ToString().ToLowerInvariant()}");

        if (!string.IsNullOrEmpty(widget.title) || widget.symbol != BossWidgetSymbol.None)
        {
            var header = new VisualElement { pickingMode = PickingMode.Ignore };
            header.AddToClassList("boss-widget-header");
            AddSymbol(header, widget.symbol);
            AddLabel(header, "boss-widget-title", widget.title);
            Root.Add(header);
        }
        Body.AddToClassList("boss-widget-body");
        Root.Add(Body);
        _hint = AddLabel(Root, "boss-widget-hint", string.Empty);
    }

    public void Refresh(IBossState state)
    {
        bool isVisible = _widget.IsVisible(state);
        Root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        if (!isVisible)
            return;

        ShowText(_hint, GetHint(state));
        Show(state);
    }

    protected abstract void Show(IBossState state);

    protected virtual string GetHint(IBossState state) => _widget.GetHint(state);

    protected static void ShowText(Label label, string text)
    {
        label.text = text;
        label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
    }

    protected static Label AddLabel(VisualElement parent, string className, string text)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(className);
        parent.Add(label);
        return label;
    }

    private static void AddSymbol(VisualElement parent, BossWidgetSymbol symbol)
    {
        if (symbol == BossWidgetSymbol.None)
            return;

        var icon = new VisualElement { pickingMode = PickingMode.Ignore };
        icon.AddToClassList("boss-widget-symbol");
        icon.AddToClassList($"widget-symbol--{symbol.ToString().ToLowerInvariant()}");
        parent.Add(icon);
    }
}
