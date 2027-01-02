using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The virtual cards of one hero, with one tab for the hand and one for the items. It opens with a tap on
// the cards beside a hero, follows the hero whose turn it is and stays open until it is minimized.
public sealed class HandView : HudView
{
    private const string OpenClass = "hand-open";
    private const string OpenTabClass = "hand-tab--open";

    private readonly VisualElement _root;
    private readonly VisualElement _panel;
    private readonly Label _title;
    private readonly Button _handTab;
    private readonly Button _itemsTab;
    private readonly VisualElement _piles;
    private readonly Button _drawPile;
    private readonly Label _drawCount;
    private readonly Label _discardCount;
    private readonly ScrollView _hand;
    private readonly ScrollView _actions;
    private readonly VisualElement _popup;
    private readonly VisualElement _popupCard;
    private readonly Label _obstacle;
    private readonly Button _playButton;

    // The hero whose cards were tapped, until the next turn. Null: the hero whose turn it is.
    private Player _viewed;
    private bool _isOpen;
    private bool _showsItems;
    private bool _wasFromPile;
    private int _shownOwn;

    // The card shown large, and what its button does.
    private CardData _shownCard;
    private bool _isItemShown;

    public HandView(VisualElement root, GameSession session, IFightControl control) : base(session, control)
    {
        _root = root;
        _panel = root.Q("hand-panel");
        _title = root.Q<Label>("hand-title");
        _handTab = root.Q<Button>("hand-tab");
        _itemsTab = root.Q<Button>("items-tab");
        _piles = root.Q("hand-piles");
        _drawPile = root.Q<Button>("draw-pile");
        _drawCount = root.Q<Label>("draw-pile-count");
        _discardCount = root.Q<Label>("discard-count");
        _hand = root.Q<ScrollView>("hand-cards");
        _actions = root.Q<ScrollView>("hand-actions");
        _popup = root.Q("card-popup");
        _popupCard = root.Q("card-popup-card");
        _obstacle = root.Q<Label>("card-popup-obstacle");
        _playButton = root.Q<Button>("card-popup-play");

        Bind(() => { }, () => root.RemoveFromClassList(OpenClass));
        SetVisible(_popup, false);
        if (session.Table == null)
        {
            SetVisible(_panel, false);
            return;
        }

        BindClick(root.Q<Button>("hand-minimize-button"), Minimize);
        BindClick(_handTab, () => ShowTab(false));
        BindClick(_itemsTab, () => ShowTab(true));
        BindClick(root.Q<Button>("card-popup-close"), HideCard);
        BindClick(_playButton, PlayShownCard);
        BindClick(_drawPile, () =>
        {
            if (IsTurnShown && Table.MustPlayFromPile)
                Control.Submit(FightMove.Of(FightAction.PlayFromPile));
        });
        // On their own screen, players always want to see their cards.
        _isOpen = control.IsOnline;
        Bind(() => control.OnChanged += RefreshOwner, () => control.OnChanged -= RefreshOwner);

        Action<Player> followPlayer = _ => Follow();
        Action<GamePhase> followPhase = _ => Follow();
        Action<bool> refresh = _ => Refresh();
        Action<string, string> refreshMessage = (title, message) => Refresh();
        Action<GamePhase, string> refreshPhase = (phase, text) => Refresh();
        GameDialogs dialogs = session.Dialogs;
        Bind(() => session.OnCurrentPlayerChanged += followPlayer, () => session.OnCurrentPlayerChanged -= followPlayer);
        Bind(() => session.OnPhaseChanged += followPhase, () => session.OnPhaseChanged -= followPhase);
        Bind(() => session.OnScanWindowUpdated += refresh, () => session.OnScanWindowUpdated -= refresh);
        Bind(() => session.Table.OnChanged += Refresh, () => session.Table.OnChanged -= Refresh);
        Bind(() => dialogs.OnPlayerSelectionChanged += refresh, () => dialogs.OnPlayerSelectionChanged -= refresh);
        Bind(() => dialogs.OnShieldSelectionChanged += refresh, () => dialogs.OnShieldSelectionChanged -= refresh);
        Bind(() => dialogs.OnMessagePopupRequested += refreshMessage, () => dialogs.OnMessagePopupRequested -= refreshMessage);
        Bind(() => dialogs.OnMessageDismissed += Refresh, () => dialogs.OnMessageDismissed -= Refresh);
        Bind(() => dialogs.OnPhasePopupRequested += refreshPhase, () => dialogs.OnPhasePopupRequested -= refreshPhase);
        Bind(() => dialogs.OnPhasePopupDismissed += Refresh, () => dialogs.OnPhasePopupDismissed -= Refresh);
        EventCallback<GeometryChangedEvent> resize = _ => Refresh();
        Bind(() => root.RegisterCallback(resize), () => root.UnregisterCallback(resize));
        Refresh();
    }

    private VirtualTable Table => Session.Table;

    public void Open(Player player)
    {
        if (!MayShow(player))
            return;

        _isOpen = true;
        _viewed = player;
        _showsItems = false;
        Refresh();
    }

    private void ShowTab(bool showsItems)
    {
        _showsItems = showsItems;
        Refresh();
    }

    private void Minimize()
    {
        _isOpen = false;
        _viewed = null;
        Refresh();
    }

    private void Follow()
    {
        _viewed = null;
        _showsItems = false;
        HideCard();
        Refresh();
    }

    // Nobody sees the cards of the others.
    private bool MayShow(Player player) => player != null && Session.UsesVirtualCards(player) && Control.Controls(player);

    private Player ShownPlayer
    {
        get
        {
            Player player = _viewed ?? (Session.CurrentPhase == GamePhase.Action ? Session.CurrentPlayer : null);
            if (MayShow(player))
                return player;
            return Control.IsOnline ? Session.Players.FirstOrDefault(MayShow) : null;
        }
    }

    // Somebody else may have taken over a hero.
    private void RefreshOwner()
    {
        if (_shownOwn == Session.Players.Count(MayShow))
            return;

        HideCard();
        Refresh();
    }

    private bool IsTurnShown => Session.CurrentPhase == GamePhase.Action && ShownPlayer == Session.CurrentPlayer && Session.IsWaitingForCard;

    // Phones held sideways are too low for the hand and the banner.
    private bool IsBannerNeeded => _root.ClassListContains("phone-landscape") && !(Session.CurrentPhase == GamePhase.Action && Session.CanScanCard)
        && (Session.Dialogs.HasActivePhasePopup || Session.Dialogs.HasActiveMessagePopup || Session.Dialogs.IsSelectingPlayer || Session.Dialogs.IsSelectingShield);

    private void Refresh()
    {
        Player player = ShownPlayer;
        _shownOwn = Session.Players.Count(MayShow);
        bool isVisible = _isOpen && player != null && !Session.IsGameOver && !IsBannerNeeded;
        SetVisible(_panel, isVisible);
        _root.EnableInClassList(OpenClass, isVisible);
        if (_shownCard != null)
            ShowObstacle();
        if (!isVisible)
            return;

        CardPiles piles = Table[player];
        bool isFromPile = IsTurnShown && Table.MustPlayFromPile;
        // The draw pile lies beside the hand.
        _showsItems &= !isFromPile || _wasFromPile;
        _wasFromPile = isFromPile;
        List<CardData> items = Table.GetItems(player).ToList();
        _handTab.text = Texts.Format($"Handkarten ({piles.Hand.Count})");
        _itemsTab.text = Texts.Format($"Gegenstände ({items.Count})");
        _handTab.EnableInClassList(OpenTabClass, !_showsItems);
        _itemsTab.EnableInClassList(OpenTabClass, _showsItems);
        SetVisible(_piles, !_showsItems);
        _title.text = isFromPile
            ? Texts.Format($"{player.DisplayName}: Tippe auf den Nachziehstapel")
            : _showsItems ? items.Count > 0 ? Texts.Format($"{player.DisplayName}: Ein Gegenstand kostet 1 Aktion") : Texts.Format($"{player.DisplayName}: In diesem Kampf gibt es keine Gegenstände")
            : Texts.Format($"{player.DisplayName}: {piles.Hand.Count} von {VirtualTable.GetHandLimit(player)} Handkarten");
        _drawCount.text = piles.DrawPile.Count.ToString();
        _drawPile.EnableInClassList("draw-pile--ready", isFromPile);
        _discardCount.text = Texts.Format($"Ablage: {piles.DiscardPile.Count}") + (piles.Lost.Count > 0 ? Texts.Format($"\nVerloren: {piles.Lost.Count}") : string.Empty);
        _discardCount.EnableInClassList("discard-count--long", piles.Lost.Count > 0);
        if (_showsItems)
            ShowItems(items);
        else
            ShowHand(piles);
        ShowActions(player);
    }

    private void ShowHand(CardPiles piles)
    {
        _hand.Clear();
        foreach (CardData card in piles.Hand)
        {
            var view = new CardView(card, () => ShowCard(card, false), "card--hand");
            view.EnableInClassList("card--out", IsTurnShown && Table.FindObstacle(card) != null);
            _hand.Add(view);
        }
    }

    // They look like the cards, with a note how many are left.
    private void ShowItems(IEnumerable<CardData> items)
    {
        _hand.Clear();
        foreach (CardData item in items)
        {
            var view = new CardView(item, () => ShowCard(item, true), "card--hand") { name = "item-card" };
            int? left = Table.GetUsesLeft(item);
            view.SetSelected(false, left.HasValue ? $"{left}×" : null);
            view.EnableInClassList("card--out", left == 0 || (IsTurnShown && Table.FindItemObstacle(item) != null));
            _hand.Add(view);
        }
    }

    // Only for the hero whose turn it is.
    private void ShowActions(Player player)
    {
        _actions.Clear();
        if (!IsTurnShown)
            return;

        if (Table.MustPlayRandomCard(player) && !Session.IsNextCardFromPile)
            AddAction("random-card-button", Texts.Get("Zufällige Karte spielen"), () => Control.Submit(FightMove.Of(FightAction.PlayRandomCard))).AddToClassList("hand-action--important");
        AddAction("skip-action-button", Texts.Get("Aktion auslassen"), () => Control.Submit(FightMove.Of(FightAction.SkipAction)));
    }

    private Button AddAction(string name, string text, Action onTap)
    {
        var button = new Button(onTap) { name = name, text = text };
        button.AddToClassList("hand-action");
        _actions.Add(button);
        return button;
    }

    // Large enough to read, with the button that plays it.
    private void ShowCard(CardData card, bool isItem)
    {
        _shownCard = card;
        _isItemShown = isItem;
        _popupCard.Clear();
        _popupCard.Add(new CardView(card, null, "card--large"));
        _playButton.text = isItem ? Texts.Get("Benutzen") : Texts.Get("Spielen");
        ShowObstacle();
        SetVisible(_popup, true);
    }

    private void ShowObstacle()
    {
        string obstacle = !IsTurnShown ? Texts.Get("Dieser Held ist gerade nicht an der Reihe.")
            : _isItemShown ? Table.FindItemObstacle(_shownCard)
            : Table.FindObstacle(_shownCard);
        _obstacle.text = obstacle;
        SetVisible(_obstacle, obstacle != null);
        SetVisible(_playButton, obstacle == null);
    }

    private void HideCard()
    {
        _shownCard = null;
        SetVisible(_popup, false);
    }

    private void PlayShownCard()
    {
        CardData card = _shownCard;
        HideCard();
        _showsItems = false;
        Control.Submit(FightMove.Play(_isItemShown ? FightAction.UseItem : FightAction.PlayHandCard, card.name));
    }
}
