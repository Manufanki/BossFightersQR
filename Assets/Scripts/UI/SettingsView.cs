using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The settings button and window (SettingsWindow.uxml), used by the menu and the fight. Every
// setting is one "settings-section" in the UXML.
public sealed class SettingsView : UiView
{
    private readonly GameSettings _settings;
    private readonly Func<IReadOnlyList<Player>> _getPlayers;
    private readonly VisualElement _popup;
    private readonly Button _manualButton;
    private readonly Button _automaticButton;
    private readonly Label _trackingHint;
    private readonly VisualElement _startHealthSection;
    private readonly VisualElement _rows;
    private readonly Dictionary<int, StepperRow> _startHealthRows = new Dictionary<int, StepperRow>();

    // The players at the table may change between two visits of the window.
    public SettingsView(VisualElement root, GameSettings settings, Func<IReadOnlyList<Player>> getPlayers)
    {
        _settings = settings;
        _getPlayers = getPlayers;
        _popup = root.Q("settings-popup");
        _manualButton = root.Q<Button>("track-manual-button");
        _automaticButton = root.Q<Button>("track-automatic-button");
        _trackingHint = root.Q<Label>("tracking-hint");
        _startHealthSection = root.Q("start-health-section");
        _rows = root.Q("start-health-rows");

        BindClick(root.Q<Button>("settings-button"), Open);
        BindClick(root.Q<Button>("close-settings-button"), Close);
        BindClick(_manualButton, ChooseManual);
        BindClick(_automaticButton, ChooseAutomatic);
        Bind(() => settings.OnChanged += Refresh, () => settings.OnChanged -= Refresh);
        Close();
        Refresh();
    }

    public void Open()
    {
        BuildStartHealthRows();
        Refresh();
        SetVisible(_popup, true);
    }

    private void Close() => SetVisible(_popup, false);
    private void ChooseManual() => _settings.TrackHeroes = false;
    private void ChooseAutomatic() => _settings.TrackHeroes = true;

    private void BuildStartHealthRows()
    {
        _rows.Clear();
        _startHealthRows.Clear();
        foreach (Player player in _getPlayers().Where(player => !player.HasKnownCards))
        {
            int number = player.PlayerNumber;
            var row = new StepperRow(player.DisplayName, step => _settings.SetStartHealth(number, _settings.GetStartHealth(number) + step));
            _startHealthRows[number] = row;
            _rows.Add(row);
        }
    }

    private void Refresh()
    {
        bool isAutomatic = _settings.TrackHeroes;
        _manualButton.EnableInClassList("settings-option--selected", !isAutomatic);
        _automaticButton.EnableInClassList("settings-option--selected", isAutomatic);
        _trackingHint.text = isAutomatic
            ? "Das Spiel verrechnet Schaden, Heilung und Gift eurer Helden. Tippt im Kampf auf die Lebenspunkte eines Helden, um sie zu korrigieren, zum Beispiel nach einem Gegenstand."
            : "Ihr verfolgt Lebenspunkte und Statusmarken mit euren Zählern. Das Spiel sagt euch, was sich ändert.";

        SetVisible(_startHealthSection, isAutomatic && _startHealthRows.Count > 0);
        foreach (KeyValuePair<int, StepperRow> entry in _startHealthRows)
            entry.Value.ShowValue(_settings.GetStartHealth(entry.Key).ToString());
    }
}
