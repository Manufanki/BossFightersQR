using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// The heroes on the seats the players chose at the table: planned boss attack, health, remaining
// actions, active player, and the player selection.
public sealed class PlayerRowView : HudView
{
    private readonly Action<Player> _openHand;
    private readonly VisualElement _screen;
    private readonly List<PlayerPanelView> _panels = new List<PlayerPanelView>();

    public PlayerRowView(VisualElement root, GameSession session, IFightControl control, Action<Player> editHero, Action<Player> openHand) : base(session, control)
    {
        _openHand = openHand;
        VisualElement row = root.Q<VisualElement>("player-row");
        row.Clear();
        _screen = row.parent;
        foreach (Player player in session.Players)
        {
            var panel = new PlayerPanelView(player, player.Seat ?? row.childCount);
            panel.OnClicked += HandleClick;
            Bind(() => player.OnActionsChanged += panel.ShowActions, () => player.OnActionsChanged -= panel.ShowActions);
            panel.ShowActions(player);
            panel.OnVitalsClicked += editHero;
            Bind(() => player.OnVitalsChanged += panel.ShowVitals, () => player.OnVitalsChanged -= panel.ShowVitals);
            panel.ShowVitals(player);
            Action<Player> makeRoom = _ => MakeRoomForTokens();
            Bind(() => player.OnVitalsChanged += makeRoom, () => player.OnVitalsChanged -= makeRoom);
            _panels.Add(panel);
            row.Add(panel.Root);
        }

        Bind(() => session.Boss.OnPlayerAttackDamageChanged += HandleAttackChanged, () => session.Boss.OnPlayerAttackDamageChanged -= HandleAttackChanged);
        Bind(() => session.Boss.OnSecretsChanged += ShowAttacks, () => session.Boss.OnSecretsChanged -= ShowAttacks);
        Bind(() => session.OnPlanVisibilityChanged += ShowAttacks, () => session.OnPlanVisibilityChanged -= ShowAttacks);
        Bind(() => session.OnCurrentPlayerChanged += ShowActivePlayer, () => session.OnCurrentPlayerChanged -= ShowActivePlayer);
        Bind(() => session.OnPhaseChanged += HandlePhaseChanged, () => session.OnPhaseChanged -= HandlePhaseChanged);
        Bind(() => session.Dialogs.OnPlayerSelectionChanged += SetSelectable, () => session.Dialogs.OnPlayerSelectionChanged -= SetSelectable);
        Bind(() => session.Heroes.OnModeChanged += ShowTracking, () => session.Heroes.OnModeChanged -= ShowTracking);
        ShowTracking();
        ShowAttacks();
        ShowActivePlayer(session.CurrentPlayer);
        SetSelectable(session.Dialogs.IsSelectingPlayer);
    }

    // While nobody has to be chosen, a tap shows the cards of the hero.
    private void HandleClick(Player player)
    {
        if ((Session.Dialogs.IsSelectingPlayer || Session.Dialogs.IsStartPlayerSelectionActive) && MayDecide)
            Control.Submit(FightMove.Of(FightAction.ChoosePlayer, player.PlayerNumber));
        else
            _openHand(player);
    }

    private void HandleAttackChanged(Player player, int damage) => ShowAttacks();

    private void ShowAttacks()
    {
        foreach (PlayerPanelView panel in _panels)
            panel.ShowAttack(Session.IsPlanVisible ? Session.Boss.GetPlannedAttack(panel.Player) : null,
                Session.Boss.Hides(BossSecret.AttackEffects));
    }

    // Health is only shown while the app keeps track of it.
    private void ShowTracking()
    {
        foreach (PlayerPanelView panel in _panels)
            panel.SetVitalsVisible(Session.Heroes.IsAutomatic);
        MakeRoomForTokens();
    }

    // Tokens of the heroes in the middle of the sides reach into the banners, whose text gives way.
    private void MakeRoomForTokens() =>
        _screen.EnableInClassList("tokens-shown", _panels.Exists(panel => panel.IsAtBanner && panel.HasTokens));

    private void HandlePhaseChanged(GamePhase phase) => ShowActivePlayer(Session.CurrentPlayer);

    // The session remembers the last player for the boss abilities, but only the action phase has turns.
    private void ShowActivePlayer(Player player)
    {
        foreach (PlayerPanelView panel in _panels)
            panel.SetActive(Session.CurrentPhase == GamePhase.Action && panel.Player == player);
    }

    private void SetSelectable(bool selectable)
    {
        foreach (PlayerPanelView panel in _panels)
            panel.SetSelectable(selectable && MayDecide);
    }
}
