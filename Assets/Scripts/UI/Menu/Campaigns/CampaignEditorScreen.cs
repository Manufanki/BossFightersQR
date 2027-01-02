using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// What the pages of the campaign editor share.
public sealed class CampaignTools
{
    public CampaignEditorSetup Setup;
    public CampaignDraft Draft;
    public EditorSheet Sheet;
    public CampaignPlace Place;
    // Builds the current page again.
    public Action Refresh;
    // To another place of the same campaign.
    public Action<CampaignPlace> Go;

    public CampaignContent Content => Draft.Content;
    public CampaignPlan Plan => Draft.Plan;
    public CampaignStage Stage => Place.Stage >= 0 && Place.Stage < Plan.stages.Count ? Plan.stages[Place.Stage] : null;

    public void Change(Action change, bool isRebuilt = true)
    {
        change();
        Draft.Touch();
        if (isRebuilt)
            Refresh();
    }

    // A place of its own, because the editor goes on.
    public CampaignPlace Remember() => new CampaignPlace { Campaign = Draft.Campaign.Id, Page = Place.Page, Stage = Place.Stage, StagePage = Place.StagePage };
}

// The campaign editor. On wide screens the stages, the inputs and a preview stand side by side; on
// upright phones first the stages are visible, then one of them.
public sealed class CampaignEditorScreen : MenuScreen
{
    private const string DetailClass = "ed-body--detail";
    private const string StageClass = "ce-stage-open";

    private readonly CampaignEditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Label _name;
    private readonly Label _saved;
    private readonly Button _undo;
    private readonly Button _redo;
    private readonly VisualElement _tabRow;
    private readonly VisualElement _stageTabRow;
    private readonly VisualElement _body;
    private readonly ScrollView _list;
    private readonly ScrollView _form;
    private readonly VisualElement _preview;

    private string _shownTabs;
    private CampaignTools _tools;
    private StoryEditor _story;
    private StageBossPage _boss;
    private StageLootPage _loot;
    private CampaignGeneralPage _general;
    private CampaignItemsPage _items;
    private CampaignCheckPage _check;
    private IVisualElementScheduledItem _clock;

    public CampaignDraft Draft => _tools?.Draft;
    private CampaignPlace Place => _tools.Place;
    private bool IsStage => Place.Page == CampaignPage.Stages && _tools.Stage != null;

    public CampaignEditorScreen(VisualElement root, CampaignEditorSetup setup, EditorSheet sheet) : base(root, "campaign-editor-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _name = root.Q<Label>("campaign-editor-name");
        _name.enableRichText = false;
        _saved = root.Q<Label>("campaign-editor-saved");
        _undo = root.Q<Button>("campaign-editor-undo-button");
        _redo = root.Q<Button>("campaign-editor-redo-button");
        _tabRow = root.Q("campaign-editor-tabs");
        _stageTabRow = root.Q("campaign-stage-tabs");
        _body = root.Q("campaign-editor-body");
        _list = root.Q<ScrollView>("campaign-editor-list");
        _form = root.Q<ScrollView>("campaign-editor-form");
        _preview = root.Q("campaign-editor-preview");
        BindClick(root.Q<Button>("campaign-editor-back-button"), GoBack);
        BindClick(_undo, () => Draft.Undo());
        BindClick(_redo, () => Draft.Redo());
        BindClick(root.Q<Button>("campaign-editor-play-button"), TryOut);
        Bind(() => { }, Close);
    }

    public void Refresh(CustomCampaign campaign, CampaignPlace place = null)
    {
        Close();
        _shownTabs = null;
        _tools = new CampaignTools { Setup = _setup, Sheet = _sheet, Draft = new CampaignDraft(_setup.Store, _setup.Open, campaign), Refresh = RefreshPage, Go = Go };
        Draft.OnTouched += ShowState;
        Draft.OnSettled += HandleSettled;
        Draft.OnReplaced += RefreshPage;
        _story = new StoryEditor(_tools);
        _boss = new StageBossPage(_tools);
        _loot = new StageLootPage(_tools);
        _general = new CampaignGeneralPage(_tools);
        _items = new CampaignItemsPage(_tools);
        _check = new CampaignCheckPage(_tools);
        _clock = Screen.schedule.Execute(Draft.Update).Every(100);
        Go(place ?? new CampaignPlace());
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            Close();
    }

    private void Close()
    {
        if (_tools == null)
            return;
        _clock.Pause();
        _sheet.CloseAll();
        _form.Clear();
        _list.Clear();
        _preview.Clear();
        Draft.Dispose();
        _tools = null;
    }

    private void Go(CampaignPlace place)
    {
        _tools.Place = place;
        _story.Forget();
        _body.EnableInClassList(DetailClass, place.Stage != CampaignPlace.Nowhere);
        RefreshPage();
        _form.scrollOffset = Vector2.zero;
    }

    private void RefreshPage()
    {
        if (_tools == null)
            return;
        // The stage may have been deleted or undone.
        if (Place.Stage >= _tools.Plan.stages.Count)
            Place.Stage = _tools.Plan.stages.Count > 0 ? _tools.Plan.stages.Count - 1 : CampaignPlace.Nowhere;
        bool hasStages = Place.Page == CampaignPage.Stages;
        _body.EnableInClassList("ed-body--no-list", !hasStages);
        _body.EnableInClassList("ed-body--no-preview", !hasStages);
        _body.EnableInClassList(DetailClass, hasStages && Place.Stage != CampaignPlace.Nowhere);
        Screen.EnableInClassList(StageClass, IsStage);
        ShowTabs();

        _list.Clear();
        _form.Clear();
        switch (Place.Page)
        {
            case CampaignPage.General: _general.Build(_form); break;
            case CampaignPage.Items: _items.Build(_form); break;
            case CampaignPage.Check: _check.Build(_form); break;
            default:
                BuildStages(_list);
                BuildStage(_form);
                break;
        }
        ShowPreview();
        ShowState();
    }

    private void ShowTabs()
    {
        List<CampaignProblem> problems = CampaignCheck.Run(_tools.Content).Where(problem => !problem.IsHint).ToList();
        // Nothing is replaced under a finger without a reason.
        string shown = $"{Place.Page} {Place.Stage} {Place.StagePage} {string.Join(",", problems.Select(problem => $"{problem.Page}{problem.Stage}{problem.StagePage}"))}";
        if (shown == _shownTabs)
            return;
        _shownTabs = shown;
        _tabRow.Clear();
        AddTab(_tabRow, Texts.Get("Etappen"), "campaign-tab-stages", Place.Page == CampaignPage.Stages, problems.Exists(problem => problem.Page == CampaignPage.Stages), () => Go(new CampaignPlace()));
        AddTab(_tabRow, Texts.Get("Allgemein"), "campaign-tab-general", Place.Page == CampaignPage.General, problems.Exists(problem => problem.Page == CampaignPage.General), () => Go(new CampaignPlace { Page = CampaignPage.General }));
        AddTab(_tabRow, Texts.Get("Gegenstände"), "campaign-tab-items", Place.Page == CampaignPage.Items, problems.Exists(problem => problem.Page == CampaignPage.Items), () => Go(new CampaignPlace { Page = CampaignPage.Items }));
        AddTab(_tabRow, Texts.Get("Prüfen"), "campaign-tab-check", Place.Page == CampaignPage.Check, false, () => Go(new CampaignPlace { Page = CampaignPage.Check }));
        _stageTabRow.Clear();
        SetVisible(_stageTabRow, IsStage);
        if (!IsStage)
            return;
        foreach ((StagePage page, string title) in new[] { (StagePage.Story, Texts.Get("Story")), (StagePage.Boss, Texts.Get("Monster")), (StagePage.Loot, Texts.Get("Beute")) })
            AddTab(_stageTabRow, title, $"stage-tab-{page.ToString().ToLowerInvariant()}", Place.StagePage == page, problems.Exists(problem => problem.Stage == Place.Stage && problem.StagePage == page), () => Go(new CampaignPlace { Stage = Place.Stage, StagePage = page }));
    }

    private static void AddTab(VisualElement row, string title, string name, bool isOpen, bool hasProblem, Action onTap)
    {
        Button button = EditorParts.Button(row, title, "ed-tab", onTap, name);
        button.EnableInClassList("ed-tab--open", isOpen);
        if (hasProblem)
        {
            Label dot = EditorParts.Text(button, "ed-dot", "!");
            dot.AddToClassList("ed-dot--tab");
            SetVisible(dot, true);
        }
    }

    private void BuildStages(VisualElement list)
    {
        CampaignPlan plan = _tools.Plan;
        Button intro = AddItem(list, Texts.Get("Einleitung"), plan.intro.Count == 0 ? Texts.Get("Noch keine Story") : DescribePages(plan.intro.Count), CampaignPlace.Intro,
            new StoryPictureView(_tools.Content.GetImage(plan.intro.Count > 0 ? plan.intro[0].picture : plan.cover, null, true)));
        intro.name = "campaign-intro-item";
        for (int i = 0; i < plan.stages.Count; i++)
        {
            int index = i;
            CampaignStage stage = plan.stages[i];
            BossData boss = _tools.Content.FindBoss(stage);
            EditorParts.Box("ce-way", list);
            Button item = AddItem(list, $"{i + 1}. {(string.IsNullOrWhiteSpace(stage.title) ? Texts.Get("Ohne Namen") : stage.title)}", boss == null ? Texts.Get("Noch kein Monster") : Texts.Format($"{boss.bossName}, Rang {boss.rank}"), i,
                new StoryPictureView(new StoryImage { Scene = _tools.Content.GetBanner(stage) }));
            item.name = "campaign-stage-item";
            VisualElement chips = EditorParts.Box("ce-chips", item.Q(className: "ed-item-text"));
            List<CampaignProblem> problems = CampaignCheck.Run(_tools.Content, i).Where(problem => !problem.IsHint).ToList();
            int pages = stage.before.Count + stage.after.Count;
            if (pages > 0)
                AddChip(chips, Texts.Get("Story"), true);
            AddChip(chips, Texts.Get("Monster"), !problems.Exists(problem => problem.StagePage == StagePage.Boss));
            bool isLootGood = !problems.Exists(problem => problem.StagePage == StagePage.Loot);
            AddChip(chips, stage.loot.Count > 0 ? GameText.GetCards(stage.loot.Count) : plan.IsLast(stage) ? Texts.Get("Ende") : Texts.Get("Beute fehlt"), isLootGood);
            VisualElement arrows = EditorParts.Box("ce-arrows", item);
            EditorParts.Icon(arrows, "art-icon-up", () => Move(index, -1), "stage-up").SetEnabled(i > 0);
            EditorParts.Icon(arrows, "art-icon-down", () => Move(index, 1), "stage-down").SetEnabled(i < plan.stages.Count - 1);
        }
        if (plan.stages.Count < CampaignPlan.MostStages)
            EditorParts.Button(list, Texts.Get("+ Neue Etappe"), "ed-wide-button", () =>
            {
                CampaignStage stage = CampaignStage.Create();
                plan.stages.Add(stage);
                Draft.Touch();
                Go(new CampaignPlace { Stage = plan.stages.Count - 1 });
            }, "new-stage-button").AddToClassList("ce-new-stage");
    }

    public static string DescribePages(int count) => count == 1 ? Texts.Get("1 Seite Story") : Texts.Format($"{count} Seiten Story");

    private static void AddChip(VisualElement chips, string text, bool isGood)
    {
        Label chip = EditorParts.Text(chips, "ce-chip", text);
        chip.EnableInClassList("ce-chip--bad", !isGood);
    }

    private Button AddItem(VisualElement list, string title, string detail, int stage, VisualElement picture)
    {
        Button item = EditorParts.Button(list, string.Empty, "ed-item", () => Go(new CampaignPlace { Stage = stage, StagePage = Place.StagePage }));
        item.AddToClassList("ce-item");
        item.EnableInClassList("ed-item--selected", Place.Stage == stage);
        VisualElement frame = EditorParts.Box("ce-thumb", item);
        frame.pickingMode = PickingMode.Ignore;
        frame.Add(picture);
        VisualElement text = EditorParts.Box("ed-item-text", item);
        text.pickingMode = PickingMode.Ignore;
        EditorParts.Text(text, "ed-item-title", title).enableRichText = false;
        EditorParts.Text(text, "ed-item-detail", detail).enableRichText = false;
        return item;
    }

    private void Move(int from, int way) => _tools.Change(() =>
    {
        List<CampaignStage> stages = _tools.Plan.stages;
        CampaignStage stage = stages[from];
        stages.RemoveAt(from);
        stages.Insert(from + way, stage);
        if (Place.Stage == from)
            Place.Stage = from + way;
        else if (Place.Stage == from + way)
            Place.Stage = from;
    });

    private void BuildStage(VisualElement form)
    {
        if (Place.Stage == CampaignPlace.Intro)
        {
            _story.BuildIntro(form);
            return;
        }
        if (!IsStage)
        {
            EditorParts.Panel(form, Texts.Get("Etappen"), Texts.Get("Jede Etappe ist ein Kampf mit einer kleinen Story davor und danach und einer Truhe voller Beute. Wählt links eine Etappe."));
            return;
        }
        switch (Place.StagePage)
        {
            case StagePage.Boss: _boss.Build(form); break;
            case StagePage.Loot: _loot.Build(form); break;
            default: _story.BuildStage(form); break;
        }
    }

    private void ShowPreview()
    {
        _preview.Clear();
        if (Place.Page != CampaignPage.Stages)
            return;
        StoryShow show = Place.StagePage == StagePage.Story || Place.Stage == CampaignPlace.Intro ? _story.GetShow() : null;
        VisualElement frame = EditorParts.Box("ce-preview", _preview);
        if (show != null)
            frame.Add(new StoryPageView(show, _story.Page));
        else if (IsStage && Place.StagePage == StagePage.Loot)
        {
            EditorParts.Picture(frame, "ce-chest", null);
            EditorParts.Text(frame, "ce-preview-text", Texts.Format($"Nach dem Sieg sind die Helden auf Rang {_tools.Content.GetRank(Place.Stage + 1)}."));
        }
        else if (IsStage)
            frame.Add(new StoryPictureView(isWide => _tools.Content.GetImage(new StoryPicture { figure = StoryPicture.StageBoss }, _tools.Stage, isWide)));
        else
            frame.Add(new StoryPictureView(isWide => _tools.Content.GetImage(_tools.Plan.cover, null, isWide)));
    }

    private void HandleSettled()
    {
        ShowState();
        ShowTabs();
        ShowPreview();
    }

    private bool IsNarrow => _list.resolvedStyle.display == DisplayStyle.None;

    private void ShowState()
    {
        bool isDetail = Place.Page == CampaignPage.Stages && Place.Stage != CampaignPlace.Nowhere;
        string title = isDetail && IsStage ? _tools.Stage.title : _tools.Plan.title;
        _name.text = string.IsNullOrWhiteSpace(title) ? Texts.Get("Ohne Namen") : title;
        string saved = Draft.IsSaved ? Texts.Get("Gespeichert") : Texts.Get("Speichert …");
        _saved.text = isDetail && IsStage ? Texts.Format($"Etappe {Place.Stage + 1} von {_tools.Plan.stages.Count}. {saved}") : saved;
        _undo.SetEnabled(Draft.CanUndo);
        _redo.SetEnabled(Draft.CanRedo);
    }

    // On phones first from the stage to the list.
    private void GoBack()
    {
        if (Place.Page == CampaignPage.Stages && IsNarrow)
            Go(new CampaignPlace());
        else
            _setup.OnBack();
    }

    // From the open stage on, otherwise from the beginning.
    private void TryOut()
    {
        int start = Mathf.Max(0, Place.Page == CampaignPage.Stages ? Place.Stage : 0);
        if (_tools.Plan.stages.Count == 0)
        {
            _sheet.Message(Texts.Get("Noch nicht bereit"), Texts.Get("Die Kampagne braucht mindestens eine Etappe."));
            return;
        }
        List<CampaignProblem> problems = CampaignCheck.Run(_tools.Content, start).Where(problem => !problem.IsHint && problem.StagePage == StagePage.Boss).ToList();
        if (problems.Count > 0)
        {
            ShowProblems(_tools, problems);
            return;
        }
        CampaignPlace place = _tools.Remember();
        Draft.Settle();
        _setup.OnTryOut(place, start);
    }

    public static void ShowProblems(CampaignTools tools, List<CampaignProblem> problems) => tools.Sheet.Pick(Texts.Get("Noch nicht bereit"), problems.Select(problem => new EditorChoice
    {
        Text = problem.Text, Detail = Texts.Get("Zur Stelle springen"), OnChosen = () => tools.Go(GetPlace(problem))
    }).ToList());

    public static CampaignPlace GetPlace(CampaignProblem problem) => new CampaignPlace { Page = problem.Page, Stage = problem.Stage, StagePage = problem.StagePage };
}
