using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The bosses of all players. Looking and playing needs no account.
public sealed class CommunityScreen : MenuScreen
{
    private const long SearchDelay = 500;

    private readonly ICommunityService _service;
    private readonly BossStore _store;
    private readonly EditorSheet _sheet;
    private readonly Action<LoadedBoss> _onOpen;
    private readonly Action<CustomBoss> _onEdit;
    private readonly TextField _search;
    private readonly Label _hint;
    private readonly VisualElement _list;
    private readonly Button _more;
    private readonly List<Texture2D> _banners = new List<Texture2D>();
    private readonly CommunityBanners _drawn;

    private IVisualElementScheduledItem _typing;
    private int _shown;
    // Answers to older questions are thrown away.
    private int _question;
    private bool _isLoadingBoss;

    public CommunityScreen(VisualElement root, ICommunityService service, BossStore store, EditorSheet sheet, BossPictures pictures, Func<string, BossData> findTemplate,
        Action onBack, Action<LoadedBoss> onOpen, Action<CustomBoss> onEdit) : base(root, "community-screen")
    {
        _service = service;
        _store = store;
        _sheet = sheet;
        _drawn = new CommunityBanners(pictures, findTemplate);
        _onOpen = onOpen;
        _onEdit = onEdit;
        _search = root.Q<TextField>("community-search");
        _hint = root.Q<Label>("community-hint");
        _list = root.Q("community-list");
        _more = root.Q<Button>("community-more-button");
        _search.textEdition.placeholder = Texts.Get("Boss oder Name suchen");
        BindClick(root.Q<Button>("community-back-button"), onBack);
        BindClick(_more, LoadMore);
        EventCallback<ChangeEvent<string>> typed = _ => SearchSoon();
        Bind(() => _search.RegisterValueChangedCallback(typed), () =>
        {
            _search.UnregisterValueChangedCallback(typed);
            Clear();
        });
    }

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
        _isLoadingBoss = false;
        _shown = 0;
        _list.Clear();
        SetVisible(_more, false);
        foreach (Texture2D banner in _banners)
            UnityEngine.Object.Destroy(banner);
        _banners.Clear();
        _drawn.Clear();
    }

    private void LoadMore()
    {
        int question = ++_question;
        SetVisible(_more, false);
        _hint.text = Texts.Get("Bosse werden geladen …");
        _service.List(_search.value.Trim(), false, _shown, reply =>
        {
            if (question != _question)
                return;
            if (reply.error.Length > 0)
            {
                _hint.text = CommunityErrors.Describe(reply.error);
                _more.text = Texts.Get("Noch einmal versuchen");
                SetVisible(_more, true);
                return;
            }
            _shown += reply.bosses.Count;
            foreach (CommunityEntry entry in reply.bosses)
                _list.Add(CreateCard(entry));
            _hint.text = _shown > 0 ? Texts.Get("Tippt auf einen Boss, um gegen ihn zu kämpfen.")
                : _search.value.Trim().Length > 0 ? Texts.Get("Dazu gibt es keinen Boss.") : Texts.Get("Hier ist noch niemand. Baut im Monster-Editor den ersten Boss und ladet ihn hoch.");
            _more.text = Texts.Get("Weitere Bosse");
            SetVisible(_more, reply.hasMore);
        });
    }

    private VisualElement CreateCard(CommunityEntry entry)
    {
        VisualElement box = EditorParts.Box("my-boss");
        var card = new BannerCard(entry.name, _drawn.GetBanner(entry), () => Load(entry, _onOpen)) { name = "community-card" };
        box.Add(card.WithStar(entry.rank));
        EditorParts.Text(box, "my-boss-state", entry.isMine ? Texts.Format($"{entry.health} Leben, von dir") : Texts.Format($"{entry.health} Leben, von {entry.author}"));
        EditorParts.Button(EditorParts.Box("my-boss-buttons", box), Texts.Get("Als Vorlage nehmen"), "ed-button", () => Load(entry, loaded =>
        {
            CustomBoss copy = _store.Add(loaded.Boss, loaded.ReadPicture);
            copy.Data.bossName = Texts.Format($"{copy.Data.bossName} (Kopie)");
            _store.Save(copy);
            _onEdit(copy);
        }), "community-copy");
        if (entry.banner.Length > 0)
            ShowBanner(entry.banner, card);
        return box;
    }

    private void ShowBanner(string path, BannerCard card) => _service.DownloadPicture(path, bytes =>
    {
        // The list may be gone by now.
        if (card.panel == null || !_list.Contains(card))
            return;
        Texture2D banner = BossPictures.Decode(bytes);
        if (banner == null)
            return;
        _banners.Add(banner);
        card.Picture.style.backgroundImage = new StyleBackground(banner);
    });

    private void Load(CommunityEntry entry, Action<LoadedBoss> onLoaded)
    {
        if (_isLoadingBoss)
            return;
        _isLoadingBoss = true;
        string before = _hint.text;
        _hint.text = Texts.Format($"„{entry.name}“ wird geladen …");
        int question = _question;
        BossLoader.Load(_service, entry, (loaded, error) =>
        {
            if (question != _question)
                return;
            _isLoadingBoss = false;
            _hint.text = before;
            if (loaded == null)
                _sheet.Message(Texts.Get("Das ging nicht"), CommunityErrors.Describe(error));
            else
                onLoaded(loaded);
        });
    }
}
