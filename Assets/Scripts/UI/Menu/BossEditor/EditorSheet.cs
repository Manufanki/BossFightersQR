using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// One entry of a list to pick from.
public sealed class EditorChoice
{
    public string Text;
    public string Detail;
    public string Group;
    // Only found by the search, never shown.
    public string Keywords;
    public string Art;
    public Texture2D Picture;
    public bool IsChosen;
    public Action OnChosen;
}

// The window on top of the editor. Windows can open further windows; closing one leads back.
public sealed class EditorSheet : UiView
{
    // Short lists need no search.
    private const int SearchFrom = 14;

    private sealed class Page
    {
        public string Title;
        public Action<VisualElement> Build;
        public Action OnClosed;
        // Nothing has happened yet when a choice or question is closed.
        public bool IsQuestion;
    }

    private readonly VisualElement _sheet;
    private readonly Label _title;
    private readonly ScrollView _content;
    private readonly Button _close;
    private readonly List<Page> _pages = new List<Page>();

    public bool IsOpen => _pages.Count > 0;

    public EditorSheet(VisualElement root)
    {
        _sheet = root.Q("editor-sheet");
        _title = root.Q<Label>("editor-sheet-title");
        _content = root.Q<ScrollView>("editor-sheet-content");
        _close = root.Q<Button>("editor-sheet-close");
        BindClick(_close, Close);
        Bind(() => SetVisible(_sheet, false), () => SetVisible(_sheet, false));
    }

    public void Open(string title, Action<VisualElement> build, Action onClosed = null, bool isQuestion = false)
    {
        _pages.Add(new Page { Title = title, Build = build, OnClosed = onClosed, IsQuestion = isQuestion });
        Show();
    }

    // Builds the open window again, after something in it has changed.
    public void Refresh()
    {
        if (IsOpen)
            Show();
    }

    public void Close()
    {
        if (!IsOpen)
            return;
        Page page = _pages[_pages.Count - 1];
        _pages.RemoveAt(_pages.Count - 1);
        page.OnClosed?.Invoke();
        Show();
    }

    public void CloseAll()
    {
        while (IsOpen)
            Close();
    }

    private void Show()
    {
        SetVisible(_sheet, IsOpen);
        _content.Clear();
        if (!IsOpen)
            return;
        Page page = _pages[_pages.Count - 1];
        _title.text = page.Title;
        _close.text = page.IsQuestion ? Texts.Get("Abbrechen") : Texts.Get("Fertig");
        page.Build(_content);
    }

    public void Message(string title, string text) => Open(title, content => EditorParts.Text(content, "ed-sheet-text", text));

    public void Ask(string title, string text, string answer, Action onYes) => Open(title, content =>
    {
        EditorParts.Text(content, "ed-sheet-text", text);
        EditorParts.Button(content, answer, "ed-wide-button", () =>
        {
            Close();
            onYes();
        }, "editor-sheet-yes");
    }, isQuestion: true);

    public void Pick(string title, IReadOnlyList<EditorChoice> choices) => Open(title, content =>
    {
        VisualElement list = EditorParts.Box("ed-choices");
        if (choices.Count >= SearchFrom)
        {
            TextField search = EditorParts.Input(content, string.Empty, false, text => ShowChoices(list, choices, text));
            search.textEdition.placeholder = Texts.Get("Suchen");
        }
        content.Add(list);
        ShowChoices(list, choices, string.Empty);
    }, isQuestion: true);

    private void ShowChoices(VisualElement list, IReadOnlyList<EditorChoice> choices, string search)
    {
        list.Clear();
        string group = null;
        foreach (EditorChoice choice in choices.Where(choice => Contains(choice.Text, search) || Contains(choice.Detail, search) || Contains(choice.Group, search) || Contains(choice.Keywords, search)))
        {
            if (!string.IsNullOrEmpty(choice.Group) && choice.Group != group)
                EditorParts.Text(list, "ed-group", choice.Group);
            group = choice.Group;

            Button button = EditorParts.Button(list, string.Empty, "ed-pick", () =>
            {
                Close();
                choice.OnChosen();
            }, "editor-pick");
            button.EnableInClassList("ed-pick--chosen", choice.IsChosen);
            if (choice.Picture != null)
                EditorParts.Picture(button, "ed-pick-picture", null).style.backgroundImage = new StyleBackground(choice.Picture);
            else if (!string.IsNullOrEmpty(choice.Art))
                EditorParts.Picture(button, "ed-pick-art", choice.Art);
            VisualElement text = EditorParts.Box("ed-pick-text", button);
            text.pickingMode = PickingMode.Ignore;
            EditorParts.Text(text, "ed-pick-name", choice.Text);
            if (!string.IsNullOrEmpty(choice.Detail))
                EditorParts.Text(text, "ed-pick-detail", choice.Detail);
        }
    }

    private static bool Contains(string text, string search) =>
        string.IsNullOrEmpty(search) || text != null && text.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0;
}
