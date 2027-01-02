using System;
using System.Linq;
using UnityEngine.UIElements;

// The campaigns of all players. Looking and playing needs no account.
public sealed class CommunityCampaignsScreen : MenuScreen
{
    private const long SearchDelay = 500;

    private readonly CampaignEditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Action<CampaignContent> _onPlay;
    private readonly Action<CustomCampaign> _onEdit;
    private readonly TextField _search;
    private readonly Label _hint;
    private readonly VisualElement _list;
    private readonly Button _more;
    private readonly CampaignCovers _covers;

    private IVisualElementScheduledItem _typing;
    private int _shown;
    // Answers to older questions are thrown away.
    private int _question;
    private bool _isLoading;

    public CommunityCampaignsScreen(VisualElement root, CampaignEditorSetup setup, EditorSheet sheet, Action onBack, Action<CampaignContent> onPlay, Action<CustomCampaign> onEdit) : base(root, "community-campaigns-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _onPlay = onPlay;
        _onEdit = onEdit;
        _covers = new CampaignCovers(setup.Service, FindBoss);
        _search = root.Q<TextField>("community-campaigns-search");
        _hint = root.Q<Label>("community-campaigns-hint");
        _list = root.Q("community-campaigns-list");
        _more = root.Q<Button>("community-campaigns-more-button");
        _search.textEdition.placeholder = Texts.Get("Kampagne oder Name suchen");
        BindClick(root.Q<Button>("community-campaigns-back-button"), onBack);
        BindClick(_more, LoadMore);
        EventCallback<ChangeEvent<string>> typed = _ => SearchSoon();
        Bind(() => _search.RegisterValueChangedCallback(typed), () =>
        {
            _search.UnregisterValueChangedCallback(typed);
            Clear();
        });
    }

    private BossData FindBoss(string name) => _setup.StandardBosses.FirstOrDefault(boss => boss.name == name);

    public void Refresh()
    {
        Clear();
        LoadMore();
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            Clear();
    }

    private void SearchSoon()
    {
        _typing?.Pause();
        _typing = _search.schedule.Execute(Refresh).StartingIn(SearchDelay);
    }

    private void Clear()
    {
        _question++;
        _typing?.Pause();
        _isLoading = false;
        _shown = 0;
        _list.Clear();
        SetVisible(_more, false);
        _covers.Clear();
    }

    private void LoadMore()
    {
        int question = ++_question;
        SetVisible(_more, false);
        _hint.text = Texts.Get("Kampagnen werden geladen …");
        _setup.Service.ListCampaigns(_search.value.Trim(), false, _shown, reply =>
        {
            if (question != _question)
                return;
            if (reply.error.Length > 0)
            {
                _hint.text = CampaignErrors.Describe(reply.error);
                _more.text = Texts.Get("Noch einmal versuchen");
                SetVisible(_more, true);
                return;
            }
            _shown += reply.campaigns.Count;
            foreach (CampaignEntry entry in reply.campaigns)
                _list.Add(CreateCard(entry));
            _hint.text = _shown > 0 ? Texts.Get("Tippt auf eine Kampagne, um sie zu spielen.")
                : _search.value.Trim().Length > 0 ? Texts.Get("Dazu gibt es keine Kampagne.") : Texts.Get("Hier ist noch nichts. Baut in der Werkstatt die erste Kampagne und ladet sie hoch.");
            _more.text = Texts.Get("Weitere Kampagnen");
            SetVisible(_more, reply.hasMore);
        });
    }

    private VisualElement CreateCard(CampaignEntry entry)
    {
        VisualElement box = EditorParts.Box("my-boss");
        BannerCard card = _covers.Create(entry, () => Load(entry, _onPlay));
        card.name = "community-campaign-card";
        box.Add(card);
        string stages = MyCampaignsScreen.DescribeStages(entry.stages);
        EditorParts.Text(box, "my-boss-state", entry.isMine ? Texts.Format($"{stages} bis Rang {entry.rank}, von dir") : Texts.Format($"{stages} bis Rang {entry.rank}, von {entry.author}")).enableRichText = false;
        if (!string.IsNullOrWhiteSpace(entry.description))
        {
            Label description = EditorParts.Text(box, "my-boss-state", entry.description);
            description.AddToClassList("campaign-description");
            description.enableRichText = false;
        }
        VisualElement buttons = EditorParts.Box("my-boss-buttons", box);
        EditorParts.Button(buttons, Texts.Get("Als Vorlage nehmen"), "ed-button", () => Load(entry, content =>
        {
            CustomCampaign copy = _setup.Store.Import(content, _setup.Bosses, _setup.Cards);
            copy.Plan.title = Texts.Format($"{copy.Plan.title} (Kopie)");
            _setup.Store.Save(copy);
            content.DisposePictures();
            _onEdit(copy);
        }), "community-campaign-copy");
        MyCampaignsScreen.AddPrintButton(buttons, onDone => Load(entry, content => _setup.Print(content, _sheet, () =>
        {
            content.DisposePictures();
            onDone();
        }), onDone), "community-campaign-print");
        return box;
    }

    private void Load(CampaignEntry entry, Action<CampaignContent> onLoaded, Action onFailed = null)
    {
        if (_isLoading)
        {
            onFailed?.Invoke();
            return;
        }
        _isLoading = true;
        string before = _hint.text;
        _hint.text = Texts.Format($"„{entry.name}“ wird geladen …");
        int question = _question;
        CampaignLoader.Load(_setup.Service, entry.id, FindBoss, _setup.GameCards, (content, error) =>
        {
            if (question != _question)
                return;
            _isLoading = false;
            _hint.text = before;
            if (content == null)
            {
                onFailed?.Invoke();
                _sheet.Message(Texts.Get("Das ging nicht"), CampaignErrors.Describe(error));
            }
            else
            {
                content.Banner = entry.banner;
                onLoaded(content);
            }
        });
    }
}
