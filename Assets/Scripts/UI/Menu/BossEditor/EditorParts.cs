using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

// The small pieces every page of the boss editor is made of. Their look is in BossEditorStyle.uss.
public static class EditorParts
{
    public static VisualElement Box(string className, VisualElement parent = null, string name = null)
    {
        var box = new VisualElement { name = name };
        box.AddToClassList(className);
        parent?.Add(box);
        return box;
    }

    public static Label Text(VisualElement parent, string className, string text)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(className);
        parent.Add(label);
        return label;
    }

    public static Button Button(VisualElement parent, string text, string className, Action onClick, string name = null)
    {
        var button = new Button(onClick) { text = text, name = name };
        button.AddToClassList(className);
        parent.Add(button);
        return button;
    }

    // A square button with a picture from MenuArt.uss.
    public static Button Icon(VisualElement parent, string art, Action onClick, string name = null)
    {
        Button button = Button(parent, string.Empty, "ed-icon", onClick, name);
        Picture(button, "ed-icon-art", art);
        return button;
    }

    public static VisualElement Picture(VisualElement parent, string className, string art)
    {
        VisualElement picture = Box(className, parent);
        picture.pickingMode = PickingMode.Ignore;
        if (!string.IsNullOrEmpty(art))
            picture.AddToClassList(art);
        return picture;
    }

    // A framed part of a page with a heading.
    public static VisualElement Panel(VisualElement parent, string title, string hint = null)
    {
        VisualElement panel = Box("ed-panel", parent);
        if (!string.IsNullOrEmpty(title))
            Text(panel, "ed-heading", title);
        if (!string.IsNullOrEmpty(hint))
            Text(panel, "ed-hint", hint);
        return panel;
    }

    public static VisualElement Row(VisualElement parent, string caption)
    {
        VisualElement row = Box("ed-row", parent);
        Text(row, "ed-caption", caption);
        return row;
    }

    // A few answers side by side, one of them chosen.
    public static void Options(VisualElement parent, string caption, string[] answers, int chosen, Action<int> onChoose)
    {
        VisualElement options = Box("ed-options", string.IsNullOrEmpty(caption) ? parent : Row(parent, caption));
        for (int i = 0; i < answers.Length; i++)
        {
            int index = i;
            Button button = null;
            button = Button(options, answers[i], "ed-option", () =>
            {
                foreach (VisualElement other in options.Children())
                    other.EnableInClassList("ed-option--chosen", other == button);
                onChoose(index);
            });
            button.EnableInClassList("ed-option--chosen", i == chosen);
        }
    }

    public static TextField Input(VisualElement parent, string value, bool isLong, Action<string> onChange, int mostLetters = -1)
    {
        var field = new TextField { multiline = isLong, maxLength = mostLetters, value = value ?? string.Empty };
        field.AddToClassList("ed-input");
        field.EnableInClassList("ed-input--long", isLong);
        field.RegisterValueChangedCallback(change => onChange(change.newValue));
        parent.Add(field);
        return field;
    }

    // Reacts once the input is finished, so nobody sees half a name. Refused names jump back.
    public static TextField NameInput(VisualElement parent, string value, Func<string, bool> tryRename)
    {
        TextField field = Input(parent, value, false, _ => { });
        field.isDelayed = true;
        string current = value;
        field.RegisterValueChangedCallback(change =>
        {
            string name = change.newValue.Trim();
            if (name != current && name.Length > 0 && tryRename(name))
                current = name;
            field.SetValueWithoutNotify(current);
        });
        return field;
    }

    // A number to type or to step.
    public static void Number(VisualElement parent, string caption, decimal value, decimal min, decimal max, bool isWhole, Action<decimal> onChange)
    {
        VisualElement row = Row(parent, caption);
        decimal current = value;
        TextField field = null;
        void Set(decimal wanted)
        {
            decimal now = Math.Max(min, Math.Min(max, Math.Round(wanted, isWhole ? 0 : 2)));
            field.SetValueWithoutNotify(GameText.GetNumber(now));
            if (now == current)
                return;
            current = now;
            onChange(now);
        }

        Button(row, "-", "ed-step", () => Set(current - 1));
        field = new TextField { value = GameText.GetNumber(value), isDelayed = true };
        field.AddToClassList("ed-input");
        field.AddToClassList("ed-number");
        field.keyboardType = min < 0 || !isWhole ? TouchScreenKeyboardType.NumbersAndPunctuation : TouchScreenKeyboardType.NumberPad;
        field.RegisterValueChangedCallback(change =>
            Set(decimal.TryParse(change.newValue.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal typed) ? typed : current));
        row.Add(field);
        Button(row, "+", "ed-step", () => Set(current + 1));
    }

    // Shows a choice and opens the window to change it.
    public static Button Choice(VisualElement parent, string caption, string text, Action onOpen)
    {
        Button button = Button(Row(parent, caption), string.Empty, "ed-choice", onOpen);
        Text(button, "ed-choice-text", text);
        Picture(button, "ed-choice-arrow", "art-icon-down");
        return button;
    }

    public static Slider Slider(VisualElement parent, string caption, float value, float min, float max, Func<float, string> describe, Action<float> onChange)
    {
        VisualElement row = Row(parent, caption);
        var slider = new Slider(min, max) { value = value };
        slider.AddToClassList("ed-slider");
        row.Add(slider);
        Label label = Text(row, "ed-slider-value", describe(value));
        slider.RegisterValueChangedCallback(change =>
        {
            label.text = describe(change.newValue);
            onChange(change.newValue);
        });
        return slider;
    }
}
