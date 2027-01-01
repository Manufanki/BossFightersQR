using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Everything the editor needs from the menu around it.
public sealed class EditorSetup
{
    public BossStore Store;
    public BossPictures Pictures;
    public IReadOnlyList<BossData> Templates;
    public Func<SimulationCards> GetCards;
    public Func<IReadOnlyList<PartyMember>> GetMembers;
    public FightPreview Preview;
    public MonsterBuilder Builder;
    // The campaigns that need this boss, for a warning.
    public Func<string, IEnumerable<CustomCampaign>> FindCampaigns;
    public Action OnBack;
    public Action<CustomBoss, Difficulty> OnTrial;
}

// The boss editor: five pages around one boss. On wide screens list, inputs and preview stand side
// by side; on phones one of them is visible at a time.
public sealed class BossEditorScreen : MenuScreen
{
    private const string DetailClass = "ed-body--detail";
    private const string PreviewClass = "ed-body--preview";

    private readonly EditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Label _name;
    private readonly Label _saved;
    private readonly Button _undo;
    private readonly Button _redo;
    private readonly Button _eye;
    private readonly VisualElement _tabRow;
    private readonly VisualElement _body;
    private readonly ScrollView _list;
    private readonly ScrollView _form;
    private readonly VisualElement _preview;
    private readonly List<(EditorTab Tab, Button Button, VisualElement Dot)> _tabs = new List<(EditorTab, Button, VisualElement)>();

    private BossDraft _draft;
    private EditorTab _current;
    private IVisualElementScheduledItem _clock;

    public BossDraft Draft => _draft;
    public EditorTab CurrentTab => _current;

    public BossEditorScreen(VisualElement root, EditorSetup setup, EditorSheet sheet) : base(root, "boss-editor-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _name = root.Q<Label>("editor-name");
        _saved = root.Q<Label>("editor-saved");
        _undo = root.Q<Button>("editor-undo-button");
        _redo = root.Q<Button>("editor-redo-button");
        _eye = root.Q<Button>("editor-eye-button");
        _tabRow = root.Q("editor-tabs");
        _body = root.Q("editor-body");
        _list = root.Q<ScrollView>("editor-list");
        _form = root.Q<ScrollView>("editor-form");
        _preview = root.Q("editor-preview");
        BindClick(root.Q<Button>("editor-back-button"), GoBack);
        BindClick(_undo, () => _draft.Undo());
        BindClick(_redo, () => _draft.Redo());
        BindClick(_eye, TogglePreview);
        BindClick(root.Q<Button>("editor-trial-button"), AskForTrial);
        Bind(() => { }, Close);
    }

    public void Refresh(CustomBoss boss)
    {
        Close();
        _draft = new BossDraft(_setup.Store, _setup.Pictures, boss);
        _draft.OnTouched += ShowState;
        _draft.OnSettled += HandleSettled;
        _draft.OnReplaced += RefreshPage;

        var tools = new EditorTools
        {
            Draft = _draft, Sheet = _sheet, Pictures = _setup.Pictures, Preview = _setup.Preview, Builder = _setup.Builder,
            Refresh = RefreshPage, OpenDetail = () => OpenDetail(true), CloseDetail = () => OpenDetail(false)
        };
        tools.Fields = new FieldEditor(_draft, _sheet, _draft.Data);
        tools.Blocks = new BlockEditor(_draft, _sheet, tools.Fields);
        _tabRow.Clear();
        _tabs.Clear();
        foreach (EditorTab tab in new EditorTab[] { new GeneralTab(tools), new FightTab(tools), new ReactionsTab(tools, _setup.Templates), new DisplaysTab(tools),
            new AnalysisTab(tools, _setup.GetCards, _setup.GetMembers, JumpTo) })
        {
            EditorTab target = tab;
            Button button = EditorParts.Button(_tabRow, tab.Title, "ed-tab", () => Show(target), $"editor-tab-{tab.Name}");
            Label dot = EditorParts.Text(button, "ed-dot", "!");
            dot.AddToClassList("ed-dot--tab");
            _tabs.Add((tab, button, dot));
        }
        _clock = Screen.schedule.Execute(_draft.Update).Every(100);
        Show(_tabs[0].Tab);
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            Close();
    }

    private void Close()
    {
        if (_draft == null)
            return;
        _clock.Pause();
        _sheet.CloseAll();
        _setup.Builder.Close();
        _current?.Leave();
        _current = null;
        _draft.Dispose();
        _draft = null;
    }

    private void Show(EditorTab tab)
    {
        _current?.Leave();
        _current = tab;
        foreach ((EditorTab Tab, Button Button, VisualElement Dot) entry in _tabs)
            entry.Button.EnableInClassList("ed-tab--open", entry.Tab == tab);
        _body.EnableInClassList("ed-body--no-list", !tab.HasList);
        _body.EnableInClassList("ed-body--no-preview", !tab.HasPreview);
        // Otherwise the style sheet decides, because wide screens always show the preview.
        _eye.style.display = tab.HasPreview ? new StyleEnum<DisplayStyle>(StyleKeyword.Null) : DisplayStyle.None;
        _body.RemoveFromClassList(PreviewClass);
        OpenDetail(false);
        _form.scrollOffset = Vector2.zero;
        _preview.Clear();
        tab.BuildPreview(_preview);
        RefreshPage();
        // The browser does not survive too much new interface in a single frame.
        Screen.schedule.Execute(() =>
        {
            if (_current == tab)
                tab.RefreshPreview();
        }).StartingIn(100);
    }

    private void RefreshPage()
    {
        if (_current == null)
            return;
        _list.Clear();
        _form.Clear();
        if (_current.HasList)
            _current.BuildList(_list.contentContainer);
        _current.BuildForm(_form.contentContainer);
        ShowState();
    }

    private void ShowState()
    {
        _name.text = string.IsNullOrWhiteSpace(_draft.Data.bossName) ? Texts.Get("Ohne Namen") : _draft.Data.bossName;
        _saved.text = _draft.IsSaved ? Texts.Get("Gespeichert") : Texts.Get("Speichert …");
        _undo.SetEnabled(_draft.CanUndo);
        _redo.SetEnabled(_draft.CanRedo);
    }

    private void HandleSettled()
    {
        ShowState();
        List<BossProblem> problems = BossCheck.Run(_draft.Data);
        foreach ((EditorTab Tab, Button Button, VisualElement Dot) entry in _tabs)
            SetVisible(entry.Dot, entry.Tab.Area.HasValue && problems.Exists(problem => problem.Area == entry.Tab.Area));
        _current?.RefreshPreview();
    }

    private void OpenDetail(bool isOpen)
    {
        _body.EnableInClassList(DetailClass, isOpen);
        if (isOpen)
            _form.scrollOffset = Vector2.zero;
    }

    private void TogglePreview()
    {
        _body.ToggleInClassList(PreviewClass);
        _current.RefreshPreview();
    }

    // On phones first from the preview or the inputs to the list.
    private void GoBack()
    {
        bool isNarrow = _list.resolvedStyle.display == DisplayStyle.None;
        if (_body.ClassListContains(PreviewClass))
            TogglePreview();
        else if (_current.HasList && isNarrow && _body.ClassListContains(DetailClass))
            OpenDetail(false);
        else
            _setup.OnBack();
    }

    private void JumpTo(BossProblem problem)
    {
        EditorTab tab = _tabs.First(entry => entry.Tab.Area == problem.Area).Tab;
        if (problem.Index >= 0)
            tab.Select(problem.Index);
        Show(tab);
        if (problem.Index >= 0)
            OpenDetail(true);
    }

    private void AskForTrial()
    {
        List<BossProblem> problems = BossCheck.Run(_draft.Data);
        if (problems.Count > 0)
        {
            _sheet.Pick(Texts.Get("Noch nicht bereit"), problems.Select(problem => new EditorChoice { Text = problem.Text, Detail = Texts.Get("Zur Stelle springen"), OnChosen = () => JumpTo(problem) }).ToList());
            return;
        }
        _sheet.Pick(Texts.Get("Probekampf"), Enum.GetValues(typeof(Difficulty)).Cast<Difficulty>().Select(difficulty => new EditorChoice
        {
            Text = HeroCatalog.GetName(difficulty),
            Detail = Texts.Format($"{_draft.Data.GetMaxHP(difficulty)} Leben"),
            Art = $"art-difficulty-{(int)difficulty + 1}",
            OnChosen = () =>
            {
                CustomBoss boss = _draft.Boss;
                _draft.Settle();
                _setup.OnTrial(boss, difficulty);
            }
        }).ToList());
    }
}
