using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The way through a campaign, from the bottom to the top. What lies ahead stays a secret.
public sealed class CampaignMapScreen : MenuScreen
{
    private const float StepHeight = 168;
    private const float Margin = 110;
    private const float DotGap = 17;
    private const float DotSize = 3.5f;

    private readonly VisualElement _backdrop;
    private readonly Label _title;
    private readonly Label _star;
    private readonly Label _hint;
    private readonly ScrollView _scroll;
    private readonly VisualElement _map;
    private readonly Button _intro;
    private readonly Button _print;
    private readonly Button _next;
    private readonly Button _table;
    private readonly List<VisualElement> _nodes = new List<VisualElement>();
    private readonly Action<int> _onStage;
    private CampaignRun _run;

    public CampaignMapScreen(VisualElement root, Action onBack, Action onSettings, Action onIntro, Action onPrint, Action onTable, Action<int> onStage) : base(root, "campaign-map-screen")
    {
        _onStage = onStage;
        _backdrop = root.Q("map-backdrop");
        _title = root.Q<Label>("map-title");
        _title.enableRichText = false;
        _star = root.Q<Label>("map-star");
        _hint = root.Q<Label>("map-hint");
        _scroll = root.Q<ScrollView>("map-scroll");
        _map = root.Q("map-way");
        _intro = root.Q<Button>("map-intro-button");
        _print = root.Q<Button>("map-print-button");
        _next = root.Q<Button>("map-next-button");
        BindClick(root.Q<Button>("map-back-button"), onBack);
        BindClick(root.Q<Button>("map-settings-button"), onSettings);
        _table = root.Q<Button>("map-table-button");
        BindClick(_table, onTable);
        BindClick(_intro, onIntro);
        BindClick(_print, onPrint);
        BindClick(_next, () => _onStage(_run.Current));
        Bind(() => _map.generateVisualContent += DrawWay, () => _map.generateVisualContent -= DrawWay);
        EventCallback<GeometryChangedEvent> resized = _ => _map.MarkDirtyRepaint();
        Bind(() => _map.RegisterCallback(resized), () => _map.UnregisterCallback(resized));
    }

    public void Refresh(CampaignRun run)
    {
        _run = run;
        CampaignContent content = run.Content;
        _title.text = run.Plan.title;
        _star.text = run.Rank.ToString();
        _backdrop.Clear();
        _backdrop.Add(new StoryPictureView(isWide => new StoryImage { Scene = content.GetImage(run.Plan.cover, null, isWide).Scene }));
        EditorParts.Box("map-shade", _backdrop).pickingMode = PickingMode.Ignore;
        _hint.text = run.IsTrial ? Texts.Get("Zur Probe. Der Spielstand eurer Gruppe ändert sich nicht.") : run.IsComplete ? Texts.Get("Geschafft! Ihr habt die Kampagne gewonnen.") : string.Empty;
        SetVisible(_hint, _hint.text.Length > 0);
        SetVisible(_intro, run.Plan.intro.Count > 0);
        SetVisible(_print, content.GetOwnCards().Count > 0);
        SetVisible(_table, !run.IsTrial);
        SetVisible(_next, !run.IsComplete);
        ShowNodes();
        // The next stage in the middle. Only after the layout is the height known.
        _scroll.schedule.Execute(() => _scroll.scrollOffset = new Vector2(0, Mathf.Max(0, GetTop(run.Plan.stages.Count, run.Current) - _scroll.contentViewport.layout.height / 2))).StartingIn(50);
    }

    private static float GetTop(int count, int stage) => Margin + (count - 1 - Mathf.Min(stage, count - 1)) * StepHeight;

    private void ShowNodes()
    {
        _map.Clear();
        _nodes.Clear();
        int count = _run.Plan.stages.Count;
        _map.style.height = 2 * Margin + (count - 1) * StepHeight;
        for (int i = 0; i < count; i++)
        {
            int index = i;
            CampaignStage stage = _run.Plan.stages[i];
            bool isOpen = _run.IsOpen(i);
            bool isWon = _run.Progress.HasBeaten(stage);
            VisualElement place = EditorParts.Box("map-place", _map);
            place.pickingMode = PickingMode.Ignore;
            place.style.left = Length.Percent(i % 2 == 0 ? 29 : 71);
            place.style.top = GetTop(count, i);
            _nodes.Add(place);

            Button node = EditorParts.Button(place, string.Empty, "map-node", () => _onStage(index), "map-stage");
            node.EnableInClassList("map-node--won", isWon);
            node.EnableInClassList("map-node--here", i == _run.Current);
            node.EnableInClassList("map-node--later", !isOpen);
            node.SetEnabled(isOpen);
            if (isOpen && _run.Content.GetBanner(stage) is Texture2D banner)
                node.style.backgroundImage = new StyleBackground(banner);
            if (isWon)
                EditorParts.Picture(node, "map-check", null);
            if (!isOpen)
                EditorParts.Picture(node, "map-lock", null);
            string title = !isOpen ? "?" : string.IsNullOrWhiteSpace(stage.title) ? _run.Content.FindBoss(stage)?.bossName ?? Texts.Get("Ohne Namen") : stage.title;
            Label label = EditorParts.Text(place, "map-label", $"{i + 1}. {title}");
            label.enableRichText = false;
            label.EnableInClassList("map-label--here", i == _run.Current);
        }
        _map.MarkDirtyRepaint();
    }

    // The stage is a circle around the middle of the upper edge, its name stands below.
    private static Vector2 GetPoint(VisualElement place) => new Vector2(place.layout.center.x, place.layout.y);

    // Dots from stage to stage in gentle curves.
    private void DrawWay(MeshGenerationContext context)
    {
        Painter2D painter = context.painter2D;
        for (int i = 1; i < _nodes.Count; i++)
        {
            Vector2 from = GetPoint(_nodes[i - 1]), to = GetPoint(_nodes[i]);
            if (float.IsNaN(from.x) || float.IsNaN(to.x))
                return;
            Vector2 middle = new Vector2(to.x, from.y);
            painter.fillColor = _run.IsOpen(i) ? new Color(1f, 0.92f, 0.7f) : new Color(1f, 0.92f, 0.7f, 0.4f);
            int dots = Mathf.RoundToInt(((middle - from).magnitude + (to - middle).magnitude) * 0.8f / DotGap);
            for (int dot = 1; dot < dots; dot++)
            {
                float t = dot / (float)dots;
                Vector2 at = (1 - t) * (1 - t) * from + 2 * t * (1 - t) * middle + t * t * to;
                painter.BeginPath();
                painter.Arc(at, DotSize, 0, 360);
                painter.Fill();
            }
        }
    }
}
