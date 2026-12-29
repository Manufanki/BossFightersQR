using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// One window for messages and for choosing a hero or class card.
public sealed class MenuPopup : UiView
{
    // One button of the window.
    public readonly struct Option
    {
        public readonly string Text;
        public readonly string ArtClass;
        public readonly Action OnChosen;

        public Option(string text, string artClass, Action onChosen)
        {
            Text = text;
            ArtClass = artClass;
            OnChosen = onChosen;
        }
    }

    private readonly VisualElement _popup;
    private readonly Label _title;
    private readonly Label _text;
    private readonly VisualElement _options;

    public bool IsOpen { get; private set; }
    public event Action OnVisibilityChanged;

    public MenuPopup(VisualElement root)
    {
        _popup = root.Q("menu-popup");
        _title = root.Q<Label>("menu-popup-title");
        _text = root.Q<Label>("menu-popup-text");
        _options = root.Q("menu-popup-options");
        BindClick(root.Q<Button>("menu-popup-close"), Close);
        SetOpen(false);
    }

    public void ShowMessage(string title, string text) => Show(title, text, Array.Empty<Option>());

    public void Show(string title, string text, IEnumerable<Option> options)
    {
        _title.text = title;
        _text.text = text;
        SetVisible(_text, !string.IsNullOrEmpty(text));
        _options.Clear();
        foreach (Option option in options)
            _options.Add(CreateButton(option));
        SetOpen(true);
    }

    private Button CreateButton(Option option)
    {
        var button = new Button(() =>
        {
            Close();
            option.OnChosen();
        }) { name = "menu-popup-option" };
        button.AddToClassList("popup-option");

        var art = new VisualElement { pickingMode = PickingMode.Ignore };
        art.AddToClassList("popup-option-art");
        art.AddToClassList(option.ArtClass);
        button.Add(art);

        var label = new Label(option.Text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("popup-option-label");
        button.Add(label);
        return button;
    }

    private void Close() => SetOpen(false);

    private void SetOpen(bool isOpen)
    {
        IsOpen = isOpen;
        SetVisible(_popup, isOpen);
        OnVisibilityChanged?.Invoke();
    }
}
