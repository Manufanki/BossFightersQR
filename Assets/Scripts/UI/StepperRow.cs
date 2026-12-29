using System;
using UnityEngine.UIElements;

// A caption and a number with buttons to lower and raise it by one.
public sealed class StepperRow : VisualElement
{
    private readonly Label _value;

    // onStep receives -1 or +1.
    public StepperRow(string caption, Action<int> onStep)
    {
        AddToClassList("stepper-row");

        var captionLabel = new Label(caption);
        captionLabel.AddToClassList("stepper-caption");
        Add(captionLabel);

        // A plain hyphen and plus are part of every font.
        Add(CreateButton("-", "stepper-minus", () => onStep(-1)));
        _value = new Label { name = "stepper-value" };
        _value.AddToClassList("stepper-value");
        Add(_value);
        Add(CreateButton("+", "stepper-plus", () => onStep(1)));
    }

    public void ShowValue(string value) => _value.text = value;

    private static Button CreateButton(string text, string name, Action onClick)
    {
        var button = new Button(onClick) { text = text, name = name };
        button.AddToClassList("stepper-button");
        return button;
    }
}
