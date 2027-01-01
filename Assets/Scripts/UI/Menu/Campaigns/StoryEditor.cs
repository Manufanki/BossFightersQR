using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The pages of a story: before or after a fight, or at the beginning of the campaign.
public sealed class StoryEditor
{
    private const int LongestExcerpt = 60;

    private readonly CampaignTools _tools;
    private bool _isAfter;

    public int Page { get; private set; }

    public StoryEditor(CampaignTools tools) => _tools = tools;

    // Another stage starts with its first page.
    public void Forget()
    {
        Page = 0;
        _isAfter = false;
    }

    private List<StoryPage> Pages => _tools.Stage == null ? _tools.Plan.intro : _isAfter ? _tools.Stage.after : _tools.Stage.before;

    // Null without a page.
    public StoryShow GetShow()
    {
        if (Pages.Count == 0)
            return null;
        Page = Math.Min(Page, Pages.Count - 1);
        return _tools.Stage == null ? StoryShow.ForIntro(_tools.Content, null) : _isAfter ? StoryShow.After(_tools.Content, _tools.Place.Stage, null) : StoryShow.Before(_tools.Content, _tools.Place.Stage, null);
    }

    public void BuildIntro(VisualElement form)
    {
        EditorParts.Panel(form, Texts.Get("Einleitung"), Texts.Get("Diese Seiten sehen die Spieler, bevor die erste Etappe beginnt."));
        BuildPages(form);
    }

    public void BuildStage(VisualElement form)
    {
        CampaignStage stage = _tools.Stage;
        VisualElement options = EditorParts.Box("ce-when", form);
        EditorParts.Options(options, null, new[] { Texts.Format($"Vor dem Kampf ({stage.before.Count})"), Texts.Format($"Nach dem Sieg ({stage.after.Count})") }, _isAfter ? 1 : 0, chosen =>
        {
            _isAfter = chosen == 1;
            Page = 0;
            _tools.Refresh();
        });
        BuildPages(form);

        VisualElement panel = EditorParts.Panel(form, Texts.Get("Etappe"));
        EditorParts.Input(EditorParts.Row(panel, Texts.Get("Titel")), stage.title, false, text => _tools.Change(() => stage.title = text, false), 40).name = "stage-title-input";
        VisualElement buttons = EditorParts.Box("ed-buttons", panel);
        if (_tools.Plan.stages.Count < CampaignPlan.MostStages)
            EditorParts.Button(buttons, Texts.Get("Etappe kopieren"), "ed-button", Copy, "stage-copy");
        EditorParts.Button(buttons, Texts.Get("Etappe löschen"), "ed-button", () => _tools.Sheet.Ask(Texts.Get("Etappe löschen?"), Texts.Get("Ihre Story und ihre Truhe verschwinden. Monster und eigene Karten bleiben in der Werkstatt."), Texts.Get("Löschen"), () =>
        {
            _tools.Plan.stages.Remove(stage);
            _tools.Draft.Touch();
            _tools.Go(new CampaignPlace());
        }), "stage-delete").AddToClassList("ed-button--danger");
    }

    // Every card exists only once, so the copy starts with an empty chest.
    private void Copy()
    {
        var copy = UnityEngine.JsonUtility.FromJson<CampaignStage>(UnityEngine.JsonUtility.ToJson(_tools.Stage));
        copy.id = CampaignStage.Create().id;
        copy.loot.Clear();
        _tools.Plan.stages.Insert(_tools.Place.Stage + 1, copy);
        _tools.Draft.Touch();
        _tools.Go(new CampaignPlace { Stage = _tools.Place.Stage + 1 });
    }

    private void BuildPages(VisualElement form)
    {
        List<StoryPage> pages = Pages;
        Page = Math.Max(0, Math.Min(Page, pages.Count - 1));
        for (int i = 0; i < pages.Count; i++)
        {
            if (i == Page)
                BuildPage(form, pages, i);
            else
                AddItem(form, pages, i);
        }
        if (pages.Count == 0)
            EditorParts.Panel(form, null, Texts.Get("Hier steht noch nichts. Ohne Story geht es direkt weiter."));
        EditorParts.Button(form, Texts.Get("+ Neue Seite"), "ed-wide-button", () => _tools.Change(() =>
        {
            // The same place as on the page before. At the beginning nobody is there yet.
            StoryPicture last = pages.LastOrDefault()?.picture;
            pages.Add(new StoryPage { picture = new StoryPicture { scene = last != null && !last.IsUploaded ? last.scene : StoryPicture.StageBoss, figure = last != null ? last.figure : _tools.Stage != null ? StoryPicture.StageBoss : string.Empty } });
            Page = pages.Count - 1;
        }), "new-page-button");
        if (pages.Count > 0)
            EditorParts.Button(form, Texts.Get("Ansehen wie im Spiel"), "ed-wide-button", () =>
            {
                StoryShow show = GetShow();
                CampaignPlace place = _tools.Remember();
                _tools.Draft.Settle();
                _tools.Setup.OnShowStory(place, show);
            }, "show-story-button").AddToClassList("ed-button--go");
    }

    private void AddItem(VisualElement form, List<StoryPage> pages, int index)
    {
        StoryPage page = pages[index];
        Button item = EditorParts.Button(form, string.Empty, "ed-item", () =>
        {
            Page = index;
            _tools.Refresh();
        }, "story-page-item");
        VisualElement frame = EditorParts.Box("ce-thumb", item);
        frame.pickingMode = PickingMode.Ignore;
        frame.Add(new StoryPictureView(_tools.Content.GetImage(page.picture, _tools.Stage, true)));
        VisualElement text = EditorParts.Box("ed-item-text", item);
        text.pickingMode = PickingMode.Ignore;
        EditorParts.Text(text, "ed-item-title", Texts.Format($"Seite {index + 1}"));
        string excerpt = page.text.Replace("\n", " ");
        EditorParts.Text(text, "ed-item-detail", excerpt.Length > LongestExcerpt ? excerpt.Substring(0, LongestExcerpt) + " …" : excerpt).enableRichText = false;
    }

    private void BuildPage(VisualElement form, List<StoryPage> pages, int index)
    {
        StoryPage page = pages[index];
        VisualElement panel = EditorParts.Panel(form, null);
        VisualElement head = EditorParts.Box("ed-group-head", panel);
        EditorParts.Text(head, "ed-heading", Texts.Format($"Seite {index + 1} von {pages.Count}"));
        VisualElement icons = EditorParts.Box("ce-icons", head);
        EditorParts.Icon(icons, "art-icon-up", () => Move(pages, index, index - 1), "page-up").SetEnabled(index > 0);
        EditorParts.Icon(icons, "art-icon-down", () => Move(pages, index, index + 1), "page-down").SetEnabled(index < pages.Count - 1);
        EditorParts.Icon(icons, "art-trash", () => _tools.Change(() => pages.RemoveAt(index)), "page-delete");

        VisualElement picture = EditorParts.Box("ce-picture", panel);
        picture.Add(new StoryPictureView(_tools.Content.GetImage(page.picture, _tools.Stage, true)));
        new StoryPictureEditor(_tools).Add(panel, page.picture, _tools.Stage);

        Label count = null;
        TextField text = EditorParts.Input(panel, page.text, true, typed => _tools.Change(() =>
        {
            page.text = typed;
            count.text = CountLetters(typed);
        }, false), StoryPage.MostLetters);
        text.name = "page-text-input";
        count = EditorParts.Text(panel, "ce-letters", CountLetters(page.text));
    }

    private static string CountLetters(string text) => Texts.Format($"{text.Length} von {StoryPage.MostLetters} Zeichen");

    private void Move(List<StoryPage> pages, int from, int to) => _tools.Change(() =>
    {
        StoryPage page = pages[from];
        pages.RemoveAt(from);
        pages.Insert(to, page);
        Page = to;
    });
}
