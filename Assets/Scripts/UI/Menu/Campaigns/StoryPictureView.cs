using System;
using UnityEngine;
using UnityEngine.UIElements;

// A place with somebody in front of it. Wide or upright, whichever fits better.
public sealed class StoryPictureView : VisualElement
{
    private readonly Func<bool, StoryImage> _getImage;
    private readonly VisualElement _figure;
    private bool? _isWide;

    public StoryPictureView(Func<bool, StoryImage> getImage)
    {
        _getImage = getImage;
        pickingMode = PickingMode.Ignore;
        AddToClassList("story-picture");
        _figure = EditorParts.Picture(this, "story-picture", null);
        RegisterCallback<GeometryChangedEvent>(change => Show(change.newRect.width > change.newRect.height));
    }

    // For small pictures in lists, which are always wide.
    public StoryPictureView(StoryImage image) : this(_ => image) => Show(true);

    private void Show(bool isWide)
    {
        if (_isWide == isWide)
            return;
        _isWide = isWide;
        StoryImage image = _getImage(isWide);
        style.backgroundImage = image.Scene != null ? new StyleBackground(image.Scene) : new StyleBackground(StyleKeyword.Null);
        _figure.style.backgroundImage = image.Figure != null ? new StyleBackground(image.Figure) : new StyleBackground(StyleKeyword.Null);
    }
}

// One page of a story as the players see it. Also the preview of the editor, then without buttons.
public sealed class StoryPageView : VisualElement
{
    public StoryPageView(StoryShow show, int index, Action onNext = null, Action onSkip = null)
    {
        StoryPage page = show.Pages[index];
        AddToClassList("story-page");
        Add(new StoryPictureView(isWide => show.Content.GetImage(page.picture, show.Stage, isWide)));
        if (onSkip != null && show.Pages.Count - index > 1)
            EditorParts.Button(this, Texts.Get("Überspringen"), "story-skip", onSkip, "story-skip-button");

        VisualElement box = EditorParts.Box("story-box", this);
        EditorParts.Text(box, "story-kicker", show.Kicker);
        if (index == 0 && !string.IsNullOrWhiteSpace(show.Title))
            EditorParts.Text(box, "story-title", show.Title).enableRichText = false;
        // The players write what they like, so nothing of it is read as formatting.
        Label text = EditorParts.Text(box, "story-text", page.text);
        text.name = "story-text";
        text.enableRichText = false;

        VisualElement footer = EditorParts.Box("story-footer", box);
        VisualElement dots = EditorParts.Box("story-dots", footer);
        for (int i = 0; i < show.Pages.Count && show.Pages.Count > 1; i++)
            EditorParts.Box("story-dot", dots).EnableInClassList("story-dot--here", i == index);
        if (index == show.Pages.Count - 1 && !string.IsNullOrEmpty(show.LastHint))
            EditorParts.Text(footer, "story-hint", show.LastHint);
        Button next = EditorParts.Button(footer, string.Empty, "icon-button", onNext, "story-next-button");
        next.AddToClassList("art-button-next");
        next.AddToClassList("story-next");
        next.SetEnabled(onNext != null);
    }
}

// Pages that are shown one after the other.
public sealed class StoryShow
{
    public CampaignContent Content;
    // Null outside of a stage.
    public CampaignStage Stage;
    public System.Collections.Generic.IReadOnlyList<StoryPage> Pages;
    public string Kicker;
    public string Title;
    public string LastHint;
    public Action OnDone;

    public static StoryShow ForIntro(CampaignContent content, Action onDone) => new StoryShow
    {
        Content = content, Pages = content.Plan.intro, Kicker = Texts.Get("Einleitung"), Title = content.Plan.title, OnDone = onDone
    };

    public static StoryShow Before(CampaignContent content, int stage, Action onDone) => new StoryShow
    {
        Content = content, Stage = content.Plan.stages[stage], Pages = content.Plan.stages[stage].before, Kicker = Texts.Format($"Etappe {stage + 1}"), Title = content.Plan.stages[stage].title, OnDone = onDone
    };

    public static StoryShow After(CampaignContent content, int stage, Action onDone) => new StoryShow
    {
        Content = content, Stage = content.Plan.stages[stage], Pages = content.Plan.stages[stage].after, Kicker = Texts.Get("Nach dem Sieg"),
        LastHint = stage < content.Plan.stages.Count - 1 ? Texts.Get("Der Weg zur nächsten Etappe ist frei.") : Texts.Get("Ende"), OnDone = onDone
    };
}
