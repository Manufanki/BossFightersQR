using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// After the last hit: the boss falls out of the picture, confetti flies, and if the group has a new
// rank, a chest with the new cards appears. The sizes and movements are in VictoryStyle.uss.
public sealed class VictoryView : HudView
{
    // Milliseconds: the number over the boss and its health bar come first.
    private const int FallStart = 1500;
    private const int Trembling = 450;
    private const int ConfettiStart = FallStart + Trembling + 700;
    private const int ResultStart = ConfettiStart + 1900;
    private const int ChestOpening = 650;
    private const int CardDelay = 130;

    // Later cards follow more quickly, but never all in the same frame.
    private const int LongestQueue = 12;
    private const int LateCardDelay = 40;

    // Hides the banners and shields while the boss falls.
    private const string FallingClass = "boss-falling";
    private const string DefeatedClass = "boss-defeated";

    private readonly VisualElement _root;
    private readonly HitClock _hits;
    private readonly Func<VictoryLoot> _getLoot;
    private readonly ConfettiView _confetti;
    private readonly VisualElement _figures;
    private readonly VisualElement _window;
    private readonly Label _title;
    private readonly Label _text;
    private readonly Button _chest;
    private readonly VisualElement _content;
    private readonly VisualElement _heroes;
    private readonly VisualElement _cards;
    private readonly List<HeroTab> _tabs = new List<HeroTab>();
    private readonly List<CardView> _tiles = new List<CardView>();
    private readonly List<IVisualElementScheduledItem> _steps = new List<IVisualElementScheduledItem>();
    private VictoryLoot _loot;
    private PartyMember _member;
    private bool _isOpened;

    public VictoryView(VisualElement root, GameSession session, IFightControl control, HitClock hits, Func<VictoryLoot> getLoot) : base(session, control)
    {
        _root = root;
        _hits = hits;
        _getLoot = getLoot;
        _figures = root.Q("boss-figures");
        _window = root.Q("loot-window");
        _title = root.Q<Label>("loot-title");
        _text = root.Q<Label>("loot-text");
        _chest = root.Q<Button>("loot-chest");
        _content = root.Q("loot-content");
        _heroes = root.Q("loot-heroes");
        _cards = root.Q("loot-cards");
        _confetti = new ConfettiView(root);
        Bind(() => { }, _confetti.Dispose);
        Bind(() => { }, Stop);
        BindClick(_chest, OpenChest);
        Button done = root.Q<Button>("loot-done-button");
        BindClick(done, GameScenes.OpenMenu);
        if (FightRequest.Current?.Run != null && !FightRequest.Current.IsTrial)
            done.text = Texts.Get("Weiter mit der Geschichte");
        // Online the others choose at the same time.
        Bind(() => control.OnChanged += HandleOthers, () => control.OnChanged -= HandleOthers);
        Bind(() => session.OnGameEnded += HandleGameEnded, () => session.OnGameEnded -= HandleGameEnded);

        // After a UI reload only the result is left.
        if (session.Outcome == GameOutcome.Victory)
        {
            _root.AddToClassList(DefeatedClass);
            RemoveBossFromPicture();
            ShowResult();
        }
    }

    private void HandleGameEnded(GameOutcome outcome)
    {
        if (outcome != GameOutcome.Victory)
            return;

        _root.AddToClassList(DefeatedClass);
        _root.AddToClassList(FallingClass);
        int hit = _hits.Delay;
        After(hit + FallStart, () =>
        {
            RemoveBossFromPicture();
            SetVisible(_figures, true);
        });
        for (int i = 1; i <= 5; i++)
            After(hit + FallStart + i * Trembling / 6, () => _figures.ToggleInClassList("boss-figures--tilted"));
        After(hit + FallStart + Trembling, () => _figures.AddToClassList("boss-figures--gone"));
        After(hit + ConfettiStart, _confetti.Play);
        After(hit + ResultStart, ShowResult);
    }

    private void After(int delay, Action action) => _steps.Add(_root.schedule.Execute(action).StartingIn(delay));

    // The scene stays behind and the boss gets its own layer. Without a picture of the boss alone,
    // the whole picture moves.
    private void RemoveBossFromPicture()
    {
        BossData boss = Session.Boss.Data;
        if (boss == null)
            return;

        // The figures belong to the usual pictures. A state with its own picture falls as a whole.
        BossFormData form = Session.Boss.Form;
        if (form != null && (form.fightPicture != null || form.banner != null))
        {
            Split("", form.fightPicture != null ? form.fightPicture : boss.fightPicture, boss.backdrop);
            Split("-wide", form.banner != null ? form.banner : boss.banner, boss.backdrop);
            return;
        }

        Texture2D fight = boss.fightPicture != null ? boss.fightPicture : boss.backdrop;
        Split("", boss.fightFigure != null ? boss.fightFigure : fight, boss.backdrop);
        bool isSplit = boss.bannerFigure != null && boss.bannerBackdrop != null;
        Split("-wide", isSplit ? boss.bannerFigure : boss.banner, isSplit ? boss.bannerBackdrop : boss.backdrop);
    }

    private void Split(string suffix, Texture2D figure, Texture2D scene)
    {
        _root.Q("fight-figure" + suffix).style.backgroundImage = new StyleBackground(figure);
        // A picture made by the players has no scene of its own behind the boss.
        _root.Q("fight-picture" + suffix).style.backgroundImage = new StyleBackground(scene != figure ? scene : null);
    }

    // Without new cards, the message about the victory is enough.
    private void ShowResult()
    {
        SetVisible(_figures, false);
        _loot = _getLoot();
        if (_loot == null || _loot.IsEmpty)
        {
            _root.RemoveFromClassList(FallingClass);
            return;
        }

        // The message about the victory stays hidden, it would shine through behind the chest.
        _root.AddToClassList(FallingClass);
        if (Session.Dialogs.HasActiveMessagePopup)
            Session.DismissMessagePopup();
        _title.text = Texts.Get("Sieg!");
        _text.text = Texts.Format($"{Session.Boss.BossName} ist in Runde {Session.Round} besiegt und hinterlässt euch eine Truhe.");
        SetVisible(_window, true);
        After(30, () => _window.AddToClassList("loot-window--shown"));
        IVisualElementScheduledItem wobble = _chest.schedule.Execute(() => _chest.ToggleInClassList("loot-chest--tilted")).Every(420);
        _steps.Add(wobble);
        // The light behind the chest turns slowly.
        VisualElement rays = _root.Q("loot-rays");
        _steps.Add(rays.schedule.Execute(() => rays.style.rotate = new Rotate(Angle.Degrees(Time.realtimeSinceStartup * 20 % 360))).Every(30));
    }

    private void OpenChest()
    {
        if (_isOpened)
            return;

        _isOpened = true;
        _chest.AddToClassList("loot-chest--open");
        After(ChestOpening, ShowCards);
    }

    private void ShowCards()
    {
        SetVisible(_chest, false);
        SetVisible(_content, true);
        _title.text = _loot.Cards.Count > 0 ? Texts.Get("Neue Beute!") : Texts.Get("Neue Gegenstände!");
        bool hasOneStar = _loot.Stars.Count == 1;
        _text.text = _loot.Cards.Count == 0 ? Texts.Get("Diese Gegenstände gehören ab jetzt eurer Gruppe.")
            : _loot.CardsPerHero == 1 ? Texts.Get("Jeder Held darf 1 dieser Karten in sein Deck nehmen.")
            : _loot.CardsPerHero > 1 ? Texts.Format($"Jeder Held darf {_loot.CardsPerHero} dieser Karten in sein Deck nehmen.")
            : !_loot.CanChoose ? Texts.Get("Diese Karten dürft ihr ab jetzt in eure Decks nehmen.")
            : hasOneStar ? Texts.Get("Jeder Held darf 1 dieser Karten in sein Deck nehmen.")
            : Texts.Get("Jeder Held darf 1 Karte pro Stern in sein Deck nehmen.");

        SetVisible(_heroes, _loot.CanChoose);
        if (_loot.CanChoose)
        {
            foreach (PartyMember member in _loot.Members)
            {
                var tab = new HeroTab(member, () => ShowMember(member));
                _tabs.Add(tab);
                _heroes.Add(tab);
            }
            _member = _loot.Members[0];
        }

        foreach (int stars in _loot.Stars)
            AddCards(hasOneStar ? null : Texts.Format($"Beute mit {(stars == 1 ? Texts.Get("1 Stern") : Texts.Format($"{stars} Sternen"))}"),
                _loot.Cards.Where(card => card.lootStars == stars), _loot.CanChoose);
        AddCards(_loot.Cards.Count > 0 ? Texts.Get("Neue Gegenstände der Gruppe") : null, _loot.Items, false);
        ShowChoice();
    }

    private void AddCards(string title, IEnumerable<CardData> cards, bool canChoose)
    {
        if (!cards.Any())
            return;

        if (title != null)
        {
            var label = new Label(title);
            label.AddToClassList("deck-section-title");
            _cards.Add(label);
        }
        var grid = new VisualElement();
        grid.AddToClassList("card-grid");
        _cards.Add(grid);
        foreach (CardData card in cards)
        {
            var tile = new CardView(card, canChoose ? () => Choose(card) : (Action)null, "card--loot");
            tile.AddToClassList("card--in-chest");
            grid.Add(tile);
            // One after another out of the chest. Until then they have no content, see VictoryStyle.uss.
            int position = _cards.Query<CardView>().ToList().Count;
            int delay = Mathf.Min(position, LongestQueue) * CardDelay + Mathf.Max(0, position - LongestQueue) * LateCardDelay;
            After(delay, () => tile.RemoveFromClassList("card--in-chest"));
            if (canChoose)
                _tiles.Add(tile);
        }
    }

    private void ShowMember(PartyMember member)
    {
        _member = member;
        ShowChoice();
    }

    private void Choose(CardData card)
    {
        if (_loot.Choose(_member, card))
            ShowChoice();
    }

    private void HandleOthers()
    {
        _loot?.Update();
        ShowChoice();
    }

    private void ShowChoice()
    {
        foreach (CardView tile in _tiles)
            tile.ShowOwner(_member, _loot.Party);
        foreach (HeroTab tab in _tabs)
        {
            int chosen = _loot.CountChosen(tab.Member);
            tab.Show($"{chosen}/{_loot.MostPerHero}", chosen == _loot.MostPerHero, tab.Member == _member);
        }
    }

    private void Stop()
    {
        foreach (IVisualElementScheduledItem step in _steps)
            step.Pause();
        _steps.Clear();
        _root.RemoveFromClassList(FallingClass);
        _root.RemoveFromClassList(DefeatedClass);
        _figures.RemoveFromClassList("boss-figures--gone");
        _figures.RemoveFromClassList("boss-figures--tilted");
        SetVisible(_figures, false);
        _window.RemoveFromClassList("loot-window--shown");
        _chest.RemoveFromClassList("loot-chest--open");
        _heroes.Clear();
        _cards.Clear();
        SetVisible(_window, false);
        SetVisible(_chest, true);
        SetVisible(_content, false);
    }
}
