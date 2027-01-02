using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Everything the library needs from the menu around it.
public sealed class CardLibrarySetup
{
    public ICommunityService Service;
    public CardCollection Collection;
    // The cards of the game.
    public IReadOnlyList<CardData> Cards;
    public CardPrinter Printer;
    public Action OnBack;
}

// All cards: those of the game, and those the players have uploaded. A tap says whether the players
// own a card, and only then it counts during a fight. While choosing cards for a PDF, a tap picks.
public sealed class CardLibraryScreen : MenuScreen
{
    private const long SearchDelay = 400;
    // Too many new cards in a single frame can stop the web version.
    private const int CardsPerStep = 6;
    private const int MostFound = 60;

    private sealed class Group
    {
        public string Name;
        public List<CardData> Cards;
        public Label Count;
        public Button All;
        public bool IsOpen;
    }

    private readonly CardLibrarySetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Button _gameTab;
    private readonly Button _playersTab;
    private readonly TextField _search;
    private readonly VisualElement _filter;
    private readonly Label _hint;
    private readonly ScrollView _scroll;
    private readonly VisualElement _list;
    private readonly Button _more;
    private readonly Label _count;
    private readonly VisualElement _buttons;
    private readonly List<Group> _groups;
    private readonly List<(CardView View, CardData Card)> _tiles = new List<(CardView, CardData)>();
    private readonly Queue<Action> _waiting = new Queue<Action>();

    // The cards of the players on the screen or chosen for the PDF, by their asset name.
    private readonly Dictionary<string, CustomCard> _known = new Dictionary<string, CustomCard>();
    private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();
    private readonly CardPictures _pictures;

    // The cards for the PDF in the order they were picked. Null while nobody is choosing.
    private List<CardData> _chosen;
    private bool _showsPlayers;
    private bool _onlyOwned;
    private bool _isShown;
    private bool _isPrinting;
    private IVisualElementScheduledItem _typing;
    private IVisualElementScheduledItem _adding;
    private int _shown;
    // Answers to older questions are thrown away.
    private int _question;

    public CardLibraryScreen(VisualElement root, CardLibrarySetup setup, EditorSheet sheet) : base(root, "card-library-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _groups = GameCards.GetGroups(setup.Cards).Select(group => new Group { Name = group.Name, Cards = group.Cards }).ToList();
        _pictures = new CardPictures(ReadPicture, name => setup.Cards.FirstOrDefault(card => card != null && card.name == name));
        _gameTab = root.Q<Button>("library-game-tab");
        _playersTab = root.Q<Button>("library-players-tab");
        _search = root.Q<TextField>("library-search");
        _filter = root.Q("library-filter");
        _hint = root.Q<Label>("library-hint");
        _scroll = root.Q<ScrollView>("library-scroll");
        _list = root.Q("library-list");
        _more = root.Q<Button>("library-more-button");
        _count = root.Q<Label>("library-count");
        _buttons = root.Q("library-buttons");
        BindClick(root.Q<Button>("library-back-button"), setup.OnBack);
        BindClick(_gameTab, () => ShowTab(false));
        BindClick(_playersTab, () => ShowTab(true));
        BindClick(_more, LoadMore);
        EventCallback<ChangeEvent<string>> typed = _ => SearchSoon();
        Bind(() => _search.RegisterValueChangedCallback(typed), () =>
        {
            _search.UnregisterValueChangedCallback(typed);
            Leave();
        });
    }

    public void Refresh()
    {
        _isShown = true;
        // Another PDF may have pushed ours aside.
        _isPrinting &= _setup.Printer.IsPrinting;
        _search.SetValueWithoutNotify(string.Empty);
        ShowTab(_showsPlayers);
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            Leave();
    }

    private void Leave()
    {
        _isShown = false;
        _chosen = null;
        ClearList();
        // The printer still needs the pictures.
        if (!_isPrinting)
            ForgetPictures();
    }

    private void ForgetPictures()
    {
        _pictures.DisposeAll();
        _files.Clear();
        _known.Clear();
    }

    private byte[] ReadPicture(string file) => _files.TryGetValue(file, out byte[] bytes) ? bytes : _setup.Collection.ReadPicture(file);

    private void SearchSoon()
    {
        _typing?.Pause();
        _typing = _search.schedule.Execute(ShowList).StartingIn(SearchDelay);
    }

    private void ClearList()
    {
        _question++;
        _typing?.Pause();
        _adding?.Pause();
        _waiting.Clear();
        _tiles.Clear();
        _list.Clear();
        _shown = 0;
        SetVisible(_more, false);
    }

    private void ShowTab(bool players)
    {
        _showsPlayers = players;
        _gameTab.EnableInClassList("ed-tab--open", !players);
        _playersTab.EnableInClassList("ed-tab--open", players);
        _search.textEdition.placeholder = players ? Texts.Get("Karte oder Name suchen") : Texts.Get("Karte suchen");
        _filter.Clear();
        SetVisible(_filter, players);
        EditorParts.Options(_filter, string.Empty, new[] { Texts.Get("Alle"), Texts.Get("Aktivierte") }, _onlyOwned ? 1 : 0, chosen =>
        {
            _onlyOwned = chosen == 1;
            ShowList();
        });
        _scroll.scrollOffset = Vector2.zero;
        ShowFooter();
        ShowList();
    }

    private void ShowList()
    {
        ClearList();
        string search = _search.value.Trim();
        if (!_showsPlayers)
            ShowGameCards(search);
        else if (_onlyOwned)
            ShowTakenCards(search);
        else
            LoadMore();
    }

    private string Explain() => _chosen != null ? Texts.Get("Tippt auf die Karten, die ins PDF sollen.")
        : Texts.Get("Tippt auf eine Karte, um sie zu aktivieren oder auszuschalten. Der Kampf erkennt nur die QR-Codes aktivierter Karten.");

    // The cards of the game.

    private void ShowGameCards(string search)
    {
        _hint.text = Explain();
        if (search.Length == 0)
        {
            foreach (Group group in _groups)
                AddGroup(group);
            ShowMarks();
            return;
        }
        List<CardData> found = _groups.SelectMany(group => group.Cards).Where(card => Contains(card.Title, search) || Contains(card.Text, search)).ToList();
        if (found.Count == 0)
            _hint.text = Texts.Get("Dazu gibt es keine Karte.");
        else if (found.Count > MostFound)
            _hint.text = Texts.Format($"{found.Count} Karten passen, hier stehen die ersten {MostFound}.");
        AddCards(EditorParts.Box("card-grid", _list), found.Take(MostFound));
    }

    private static bool Contains(string text, string search) => text != null && text.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0;

    private void AddGroup(Group group)
    {
        VisualElement head = EditorParts.Box("library-group", _list);
        VisualElement grid = EditorParts.Box("card-grid", _list);
        VisualElement arrow = null;
        void Show()
        {
            arrow.EnableInClassList("library-arrow--open", group.IsOpen);
            SetVisible(grid, group.IsOpen);
            if (group.IsOpen && grid.childCount == 0)
                AddCards(grid, group.Cards);
        }
        Button title = EditorParts.Button(head, string.Empty, "library-group-title", () =>
        {
            group.IsOpen = !group.IsOpen;
            Show();
        }, "library-group");
        arrow = EditorParts.Picture(title, "library-arrow", "art-icon-down");
        EditorParts.Text(title, "library-group-name", group.Name);
        group.Count = EditorParts.Text(title, "library-group-count", string.Empty);
        group.All = EditorParts.Button(head, string.Empty, "ed-button", () => MarkAll(group), "library-group-all");
        group.All.AddToClassList("library-group-all");
        Show();
    }

    private void MarkAll(Group group)
    {
        bool isOn = !group.Cards.All(IsMarked);
        if (_chosen == null)
            _setup.Collection.SetOwned(group.Cards, isOn);
        else if (isOn)
            _chosen.AddRange(group.Cards.Except(_chosen).ToList());
        else
            _chosen.RemoveAll(group.Cards.Contains);
        ShowMarks();
    }

    // The cards of the players.

    private void ShowTakenCards(string search)
    {
        List<CustomCard> cards = _setup.Collection.Taken.Where(card => search.Length == 0 || Contains(card.Data.cardName, search) || Contains(card.Author, search)).ToList();
        _hint.text = cards.Count > 0 ? Explain() : search.Length > 0 ? Texts.Get("Dazu gibt es keine Karte.") : Texts.Get("Ihr habt noch keine Karte von Spielern aktiviert.");
        VisualElement grid = EditorParts.Box("card-grid", _list);
        foreach (CustomCard card in cards)
            _waiting.Enqueue(() => AddPlayersCard(grid, card, false));
        AddStepByStep();
    }

    private void LoadMore()
    {
        int question = ++_question;
        SetVisible(_more, false);
        _hint.text = Texts.Get("Karten werden geladen …");
        _setup.Service.ListCards(_search.value.Trim(), false, _shown, reply =>
        {
            if (question != _question)
                return;
            if (reply.error.Length > 0)
            {
                _hint.text = CardErrors.Describe(reply.error);
                _more.text = Texts.Get("Noch einmal versuchen");
                SetVisible(_more, true);
                return;
            }
            VisualElement grid = _shown > 0 ? _list[0] : EditorParts.Box("card-grid", _list);
            _shown += reply.cards.Count;
            foreach (CardEntry entry in reply.cards)
                if (CardUploader.Read(entry) is CustomCard card)
                {
                    Update(card);
                    _waiting.Enqueue(() => AddPlayersCard(grid, card, entry.isMine));
                }
            AddStepByStep();
            _hint.text = _shown > 0 ? Explain()
                : _search.value.Trim().Length > 0 ? Texts.Get("Dazu gibt es keine Karte.") : Texts.Get("Hier ist noch nichts. Baut in der Werkstatt die erste Karte und ladet sie hoch.");
            _more.text = Texts.Get("Weitere Karten");
            SetVisible(_more, reply.hasMore);
        });
    }

    // Its author may have changed a card since it was switched on.
    private void Update(CustomCard card)
    {
        CustomCard taken = _setup.Collection.FindTaken(card.Id);
        if (taken != null && taken.Changed != card.Changed)
            LoadPictures(new[] { card }, isComplete =>
            {
                if (isComplete && _setup.Collection.FindTaken(card.Id) != null)
                    _setup.Collection.Take(card, ReadPicture);
            });
    }

    private void AddPlayersCard(VisualElement grid, CustomCard card, bool isMine)
    {
        // The chosen one stays the same object, or it would be in the PDF twice.
        if (_chosen != null && _chosen.Exists(chosen => chosen.name == card.Data.name))
            card = _known[card.Data.name];
        _known[card.Data.name] = card;
        VisualElement box = EditorParts.Box("library-card", grid);
        void Show()
        {
            _pictures.Apply(card);
            _pictures.Dispose();
        }
        if (card.Picture.file.Length == 0 || ReadPicture(card.Picture.file) != null)
            Show();
        CardView tile = AddCard(box, card.Data);
        EditorParts.Text(box, "my-card-state", isMine ? Texts.Get("von dir") : Texts.Format($"von {card.Author}")).enableRichText = false;
        if (card.Data.picture == null && card.Picture.file.Length > 0)
            LoadPictures(new[] { card }, isComplete =>
            {
                // The list may be gone by now.
                if (!isComplete || tile.panel == null || !_isShown)
                    return;
                Show();
                tile.Q(className: "card-picture").style.backgroundImage = new StyleBackground(card.Data.picture);
            });
    }

    private void LoadPictures(IEnumerable<CustomCard> cards, Action<bool> onDone)
    {
        List<string> missing = cards.Select(card => card.Picture.file).Where(file => file.Length > 0 && ReadPicture(file) == null).Distinct().ToList();
        int open = missing.Count;
        bool isComplete = true;
        if (open == 0)
            onDone(true);
        foreach (string file in missing)
            _setup.Service.DownloadPicture(file, bytes =>
            {
                isComplete &= bytes != null;
                if (bytes != null)
                    _files[file] = bytes;
                if (--open == 0)
                    onDone(isComplete);
            });
    }

    // Both kinds.

    private void AddCards(VisualElement grid, IEnumerable<CardData> cards)
    {
        foreach (CardData card in cards)
            _waiting.Enqueue(() => AddCard(grid, card));
        AddStepByStep();
    }

    private void AddStepByStep()
    {
        _adding?.Pause();
        void Step()
        {
            for (int i = 0; i < CardsPerStep && _waiting.Count > 0; i++)
                _waiting.Dequeue()();
            ShowMarks();
            if (_waiting.Count == 0)
                _adding?.Pause();
        }
        _adding = _list.schedule.Execute(Step).Every(0);
    }

    private CardView AddCard(VisualElement parent, CardData card)
    {
        var tile = new CardView(card, () => Toggle(card)) { name = "library-card" };
        parent.Add(tile);
        _tiles.Add((tile, card));
        return tile;
    }

    private bool IsMarked(CardData card) => _chosen != null ? _chosen.Contains(card)
        : card.IsMadeByPlayers ? _setup.Collection.FindTaken(_known[card.name].Id) != null : _setup.Collection.Owns(card);

    private void Toggle(CardData card)
    {
        if (_isPrinting)
            return;
        if (_chosen != null)
        {
            if (!_chosen.Remove(card))
                _chosen.Add(card);
        }
        else if (card.IsMadeByPlayers)
            TogglePlayersCard(_known[card.name]);
        else
            _setup.Collection.SetOwned(new[] { card }, !_setup.Collection.Owns(card));
        ShowMarks();
    }

    private void TogglePlayersCard(CustomCard card)
    {
        if (_setup.Collection.FindTaken(card.Id) != null)
        {
            // It stays on the screen and may be switched on again, so its picture is still needed.
            if (card.Picture.file.Length > 0 && ReadPicture(card.Picture.file) is byte[] jpeg)
                _files[card.Picture.file] = jpeg;
            _setup.Collection.Drop(card.Id);
            return;
        }
        LoadPictures(new[] { card }, isComplete =>
        {
            if (isComplete)
                _setup.Collection.Take(card, ReadPicture);
            else if (_isShown)
                _sheet.Message(Texts.Get("Das ging nicht"), CardErrors.Describe(CommunityErrors.NoConnection));
            if (_isShown)
                ShowMarks();
        });
    }

    private void ShowMarks()
    {
        foreach ((CardView view, CardData card) in _tiles)
        {
            bool isMarked = IsMarked(card);
            view.SetSelected(isMarked);
            view.EnableInClassList("card--out", !isMarked);
        }
        if (!_showsPlayers && _search.value.Trim().Length == 0)
            foreach (Group group in _groups.Where(group => group.Count != null))
            {
                int marked = group.Cards.Count(IsMarked);
                group.Count.text = Texts.Format($"{marked} von {group.Cards.Count}");
                group.All.text = marked == group.Cards.Count ? Texts.Get("Keine") : Texts.Get("Alle");
            }
        ShowCount();
    }

    // The PDF.

    private void ShowFooter()
    {
        _buttons.Clear();
        if (_chosen == null)
            EditorParts.Button(_buttons, Texts.Get("PDF erstellen"), "ed-button", () => Choose(new List<CardData>()), "library-choose");
        else
        {
            EditorParts.Button(_buttons, Texts.Get("Abbrechen"), "ed-button", () => Choose(null), "library-cancel");
            EditorParts.Button(_buttons, Texts.Get("Alle aktivierten"), "ed-button", ChooseOwned, "library-choose-owned");
            EditorParts.Button(_buttons, Texts.Get("PDF herunterladen"), "ed-button", Print, "library-print").AddToClassList("ed-button--go");
        }
        _buttons.SetEnabled(!_isPrinting);
        ShowCount();
    }

    private void ShowCount()
    {
        if (_isPrinting)
            return;
        int owned = _groups.SelectMany(group => group.Cards).Distinct().Count(_setup.Collection.Owns);
        _count.text = _chosen != null ? Texts.Format($"{GameText.GetCards(_chosen.Count)} ausgewählt")
            : _showsPlayers ? Texts.Format($"{GameText.GetCards(_setup.Collection.Taken.Count())} aktiviert") : Texts.Format($"{GameText.GetCards(owned)} aktiviert");
        _buttons.Q<Button>("library-print")?.SetEnabled(_chosen != null && _chosen.Count > 0);
    }

    private void Choose(List<CardData> chosen)
    {
        _chosen = chosen;
        ShowFooter();
        _hint.text = Explain();
        ShowMarks();
    }

    // Of this tab, because the other one is out of sight.
    private void ChooseOwned()
    {
        if (!_showsPlayers)
            _chosen.AddRange(_groups.SelectMany(group => group.Cards).Distinct().Where(_setup.Collection.Owns).Except(_chosen).ToList());
        else
            foreach (CustomCard card in _setup.Collection.Taken)
            {
                if (!_known.ContainsKey(card.Data.name))
                    _known[card.Data.name] = card;
                CardData data = _known[card.Data.name].Data;
                if (!_chosen.Contains(data))
                    _chosen.Add(data);
            }
        ShowMarks();
    }

    private void Print()
    {
        List<CardData> cards = _chosen.ToList();
        List<CustomCard> own = cards.Where(card => card.IsMadeByPlayers).Select(card => _known[card.name]).ToList();
        _isPrinting = true;
        _buttons.SetEnabled(false);
        _count.text = Texts.Get("Das PDF wird erstellt …");
        LoadPictures(own, isComplete =>
        {
            if (!isComplete)
            {
                Finish();
                if (_isShown)
                    _sheet.Message(Texts.Get("Das ging nicht"), CardErrors.Describe(CommunityErrors.NoConnection));
                return;
            }
            foreach (CustomCard card in own)
            {
                _pictures.Apply(card);
                _pictures.Dispose();
            }
            _setup.Printer.PrintSheets(cards, CreatePicture, done => _count.text = Texts.Format($"Das PDF wird erstellt: {done} von {cards.Count}"), pdf =>
            {
                FileSaver.SavePdf(cards.Count == 1 ? cards[0].Title : Texts.Get("Kartenbibliothek"), pdf);
                _chosen = null;
                Finish();
                if (_isShown)
                    ShowMarks();
            });
        });

        Texture2D CreatePicture(CardData card)
        {
            if (!card.IsMadeByPlayers)
                return null;
            Texture2D picture = _pictures.CreateForPrint(own.Find(other => other.Data == card));
            _pictures.Dispose();
            return picture;
        }

        void Finish()
        {
            _isPrinting = false;
            if (_isShown)
            {
                ShowFooter();
                _hint.text = Explain();
            }
            else
                ForgetPictures();
        }
    }
}
