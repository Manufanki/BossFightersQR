using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The decks of the heroes before a fight with virtual cards. A tap on a card puts it into the deck
// or takes it out; the rules are in HeroDeck.
public sealed class DeckScreen : MenuScreen
{
    private readonly IReadOnlyList<CardData> _cards;
    private readonly Action _save;
    private readonly VisualElement _heroes;
    private readonly Label _hint;
    private readonly ScrollView _scroll;
    private readonly VisualElement _sections;
    private readonly Label _count;
    private readonly Label _missing;
    private readonly Button _startButton;
    private readonly List<CardView> _tiles = new List<CardView>();
    private readonly List<(Button Tab, Label Count, PartyMember Member)> _tabs = new List<(Button, Label, PartyMember)>();

    private IReadOnlyList<PartyMember> _party = new PartyMember[0];
    private IReadOnlyList<PartyMember> _shown = new PartyMember[0];
    private PartyMember _member;
    private int _rank;
    private Action _onBack;
    private Action<IReadOnlyList<IReadOnlyList<CardData>>> _onStart;

    public DeckScreen(VisualElement root, IReadOnlyList<CardData> cards, Action save, Action openSettings) : base(root, "deck-screen")
    {
        _cards = cards;
        _save = save;
        _heroes = root.Q("deck-heroes");
        _hint = root.Q<Label>("deck-hint");
        _scroll = root.Q<ScrollView>("deck-scroll");
        _sections = root.Q("deck-sections");
        _count = root.Q<Label>("deck-count");
        _missing = root.Q<Label>("deck-missing");
        _startButton = root.Q<Button>("deck-start-button");
        BindClick(root.Q<Button>("deck-back-button"), () => _onBack());
        BindClick(root.Q<Button>("deck-settings-button"), openSettings);
        BindClick(_startButton, Start);
    }

    // onStart gets one deck per hero, in the order of the party. In an online lobby the players only
    // change one of their own.
    public void Refresh(IReadOnlyList<PartyMember> party, int rank, Action onBack, Action<IReadOnlyList<IReadOnlyList<CardData>>> onStart,
        PartyMember only = null)
    {
        _party = party;
        _shown = only != null ? new[] { only } : party;
        _rank = rank;
        _onBack = onBack;
        _onStart = onStart;
        _hint.text = rank > 0
            ? $"Tippt auf Karten, um sie einzupacken oder herauszunehmen. Von der Beute bis Rang {rank} darf jeder Held 1 Karte pro Stern mitnehmen."
            : "Tippt auf Karten, um sie einzupacken oder herauszunehmen. Beute gibt es ab Rang 1 der Gruppe.";
        BuildTabs();
        Show(_shown.Contains(_member) ? _member : _shown[0]);
    }

    private void BuildTabs()
    {
        _heroes.Clear();
        _tabs.Clear();
        foreach (PartyMember member in _shown)
        {
            var tab = new Button(() => Show(member)) { name = "deck-hero" };
            tab.AddToClassList("deck-hero");
            var picture = new VisualElement { pickingMode = PickingMode.Ignore };
            picture.AddToClassList("deck-hero-picture");
            picture.AddToClassList(HeroCatalog.GetArtClass(member.hero));
            tab.Add(picture);
            var name = new Label(string.IsNullOrWhiteSpace(member.name) ? GameText.GetName(member.hero, member.heroClass) : member.name) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("deck-hero-name");
            tab.Add(name);
            var count = new Label { name = "deck-hero-count", pickingMode = PickingMode.Ignore };
            count.AddToClassList("deck-hero-count");
            tab.Add(count);
            _heroes.Add(tab);
            _tabs.Add((tab, count, member));
        }
    }

    private void Show(PartyMember member)
    {
        _member = member;
        _sections.Clear();
        _tiles.Clear();
        _scroll.scrollOffset = UnityEngine.Vector2.zero;
        List<CardData> actions = HeroDeck.GetActionCards(_cards, member);
        AddSection($"Aktionskarten: {GameText.GetName(member.hero)}", actions.Where(card => card.heroType != HeroType.All));
        AddSection($"Aktionskarten: {GameText.GetName(member.heroClass)}", actions.Where(card => card.heroType == HeroType.All));
        for (int stars = 1; stars <= _rank; stars++)
            AddSection($"Beute mit {(stars == 1 ? "1 Stern" : $"{stars} Sternen")}: höchstens 1 Karte", HeroDeck.GetLoot(_cards, stars));
        ShowChoice();
    }

    private void AddSection(string title, IEnumerable<CardData> cards)
    {
        var label = new Label(title);
        label.AddToClassList("deck-section-title");
        _sections.Add(label);
        var grid = new VisualElement();
        grid.AddToClassList("card-grid");
        _sections.Add(grid);
        foreach (CardData card in cards)
        {
            var tile = new CardView(card, () => Toggle(card));
            grid.Add(tile);
            _tiles.Add(tile);
        }
    }

    private void Toggle(CardData card)
    {
        if (!HeroDeck.Toggle(_member, card, _cards, _party))
            return;

        _save();
        ShowChoice();
    }

    private void ShowChoice()
    {
        foreach (CardView tile in _tiles)
        {
            PartyMember owner = HeroDeck.FindOwner(tile.Card, _member, _party);
            bool isIn = HeroDeck.Contains(_member, tile.Card);
            tile.SetSelected(isIn, !isIn && owner != null ? GetShortName(owner) : null);
            tile.EnableInClassList("card--out", !isIn);
            tile.EnableInClassList("card--taken", !isIn && owner != null);
        }

        foreach ((Button tab, Label count, PartyMember member) in _tabs)
        {
            List<CardData> deck = HeroDeck.Build(member, _cards, _rank);
            count.text = deck.Count.ToString();
            count.EnableInClassList("deck-count--small", !HeroDeck.IsBigEnough(deck));
            tab.EnableInClassList("deck-hero--open", member == _member);
        }

        int size = HeroDeck.Build(_member, _cards, _rank).Count;
        bool isBigEnough = size >= HeroDeck.SmallestDeck;
        _count.text = $"{GameText.GetCards(size)} im Deck";
        _count.EnableInClassList("deck-count--small", !isBigEnough);
        List<PartyMember> unready = GetUnready();
        _missing.text = !isBigEnough ? $"Mindestens {HeroDeck.SmallestDeck} Karten, es {(size == HeroDeck.SmallestDeck - 1 ? "fehlt" : "fehlen")} {HeroDeck.SmallestDeck - size}."
            : unready.Count > 0 ? $"Zu kleine Decks: {string.Join(", ", unready.Select(GetShortName))}"
            : "Alle Decks sind bereit.";
        _startButton.EnableInClassList("icon-button--inactive", unready.Count > 0);
    }

    private static string GetShortName(PartyMember member) =>
        string.IsNullOrWhiteSpace(member.name) ? GameText.GetName(member.hero) : member.name;

    private List<PartyMember> GetUnready() => _shown.Where(member => !HeroDeck.IsBigEnough(HeroDeck.Build(member, _cards, _rank))).ToList();

    // Shows the first deck that is too small instead of starting.
    private void Start()
    {
        List<PartyMember> unready = GetUnready();
        if (unready.Count == 0)
            _onStart(_shown.Select(member => (IReadOnlyList<CardData>)HeroDeck.Build(member, _cards, _rank)).ToList());
        else if (!unready.Contains(_member))
            Show(unready[0]);
    }
}
