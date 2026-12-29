using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// One panel per player: planned boss attack, health, remaining actions, active player, and the
// player selection.
public sealed class PlayerRowView : HudView
{
    // Panels shrink above this number of players, so that all of them fit on a phone.
    private const int CrowdedCount = 4;

    private readonly List<PlayerPanelView> _panels = new List<PlayerPanelView>();

    public PlayerRowView(VisualElement root, GameSession session, Action<Player> editHero) : base(session)
    {
        VisualElement row = root.Q<VisualElement>("player-row");
        row.Clear();
        row.EnableInClassList("player-row--crowded", session.Players.Count > CrowdedCount);
        foreach (Player player in session.Players)
        {
            var panel = new PlayerPanelView(player);
            panel.OnClicked += session.HandlePlayerPanelClicked;
            Bind(() => player.OnActionsChanged += panel.ShowActions, () => player.OnActionsChanged -= panel.ShowActions);
            panel.ShowActions(player);
            panel.OnVitalsClicked += editHero;
            Bind(() => player.OnVitalsChanged += panel.ShowVitals, () => player.OnVitalsChanged -= panel.ShowVitals);
            panel.ShowVitals(player);
            _panels.Add(panel);
            row.Add(panel.Root);
        }

        Bind(() => session.Boss.OnPlayerAttackDamageChanged += HandleAttackChanged, () => session.Boss.OnPlayerAttackDamageChanged -= HandleAttackChanged);
        Bind(() => session.OnCurrentPlayerChanged += ShowActivePlayer, () => session.OnCurrentPlayerChanged -= ShowActivePlayer);
        Bind(() => session.Dialogs.OnPlayerSelectionChanged += SetSelectable, () => session.Dialogs.OnPlayerSelectionChanged -= SetSelectable);
        Bind(() => session.Heroes.OnModeChanged += ShowTracking, () => session.Heroes.OnModeChanged -= ShowTracking);
        ShowTracking();
        ShowAttacks();
        ShowActivePlayer(session.CurrentPlayer);
        SetSelectable(session.Dialogs.IsSelectingPlayer);
    }

    private void HandleAttackChanged(Player player, int damage) => ShowAttacks();

    private void ShowAttacks()
    {
        foreach (PlayerPanelView panel in _panels)
            panel.ShowAttack(Session.Boss.GetPlannedAttack(panel.Player));
    }

    // Health is only shown while the app keeps track of it.
    private void ShowTracking()
    {
        foreach (PlayerPanelView panel in _panels)
            panel.SetVitalsVisible(Session.Heroes.IsAutomatic);
    }

    private void ShowActivePlayer(Player player)
    {
        foreach (PlayerPanelView panel in _panels)
            panel.SetActive(panel.Player == player);
    }

    private void SetSelectable(bool selectable)
    {
        foreach (PlayerPanelView panel in _panels)
            panel.SetSelectable(selectable);
    }
}
