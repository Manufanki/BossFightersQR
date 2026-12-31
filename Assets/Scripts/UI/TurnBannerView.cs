using System;
using UnityEngine.UIElements;

// The banner while no instruction or message is open: whose turn it is, what has to be tapped,
// and after the fight the result with the way back to the menu.
public sealed class TurnBannerView : HudView
{
    private readonly VisualElement _banner;
    private readonly Label _title;
    private readonly Label _handHint;
    private readonly Button _menuButton;

    public TurnBannerView(VisualElement root, GameSession session) : base(session)
    {
        _banner = root.Q("turn-banner");
        _title = root.Q<Label>("turn-title");
        _handHint = root.Q<Label>("turn-hint");
        _menuButton = root.Q<Button>("back-to-menu-button");
        BindClick(_menuButton, GameScenes.OpenMenu);

        Action<bool> refresh = _ => Refresh();
        Action<Player> refreshPlayer = _ => Refresh();
        Action<string, string> refreshMessage = (title, message) => Refresh();
        GameDialogs dialogs = session.Dialogs;
        // The scan window is updated after every step, so it also covers closed dialogs.
        Bind(() => session.OnScanWindowUpdated += refresh, () => session.OnScanWindowUpdated -= refresh);
        Bind(() => session.OnCurrentPlayerChanged += refreshPlayer, () => session.OnCurrentPlayerChanged -= refreshPlayer);
        Action<GamePhase, string> refreshPhase = (phase, instruction) => Refresh();
        Bind(() => dialogs.OnPhasePopupRequested += refreshPhase, () => dialogs.OnPhasePopupRequested -= refreshPhase);
        Bind(() => dialogs.OnMessagePopupRequested += refreshMessage, () => dialogs.OnMessagePopupRequested -= refreshMessage);
        Bind(() => dialogs.OnPlayerSelectionChanged += refresh, () => dialogs.OnPlayerSelectionChanged -= refresh);
        Bind(() => dialogs.OnShieldSelectionChanged += refresh, () => dialogs.OnShieldSelectionChanged -= refresh);
        Refresh();
    }

    private void Refresh()
    {
        GameDialogs dialogs = Session.Dialogs;
        string text = dialogs.HasActivePhasePopup || dialogs.HasActiveMessagePopup ? string.Empty : Describe();
        _title.text = text;
        _title.EnableInClassList("banner-title--long", dialogs.SelectionPrompt != null && (dialogs.IsSelectingPlayer || dialogs.IsSelectingShield));
        SetVisible(_banner, text.Length > 0);
        SetVisible(_menuButton, Session.IsGameOver);
        // Only useful while the hand is closed, see CardStyle.uss.
        _handHint.EnableInClassList("turn-hint--needed", Session.Table != null && Session.CanScanCard);
    }

    private string Describe()
    {
        if (Session.IsGameOver)
            return Session.Outcome == GameOutcome.Victory ? $"Sieg in Runde {Session.Round}!" : $"Niederlage in Runde {Session.Round}";
        if (Session.Dialogs.IsSelectingPlayer)
            return Session.Dialogs.SelectionPrompt ?? "Tippt auf einen Helden.";
        if (Session.Dialogs.IsSelectingShield)
            return Session.Dialogs.SelectionPrompt ?? "Tippt auf einen Schild.";
        if (Session.CurrentPhase != GamePhase.Action || Session.CurrentPlayer == null)
            return string.Empty;
        return Session.Table is { MustPlayFromPile: true }
            ? $"{Session.CurrentPlayer.DisplayName}, spiele vom Nachziehstapel."
            : $"{Session.CurrentPlayer.DisplayName}, führe 1 Aktion durch.";
    }
}
