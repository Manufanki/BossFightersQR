using UnityEngine;
using UnityEngine.UIElements;

// A small bar with its value on it. The movement is a transition in BossWidgetStyle.uss.
public sealed class WidgetBar : VisualElement
{
    private readonly VisualElement _fill = new VisualElement { pickingMode = PickingMode.Ignore };
    private readonly Label _label = new Label { pickingMode = PickingMode.Ignore };

    public WidgetBar()
    {
        pickingMode = PickingMode.Ignore;
        AddToClassList("widget-bar");
        _fill.AddToClassList("widget-bar-fill");
        _label.AddToClassList("widget-bar-label");
        Add(_fill);
        Add(_label);
    }

    public void Show(int value, int max)
    {
        _fill.style.width = Length.Percent(Mathf.Clamp01((float)value / max) * 100);
        _label.text = value.ToString();
    }
}
