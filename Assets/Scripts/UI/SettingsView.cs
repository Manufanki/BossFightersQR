using System.Collections.Generic;
using UnityEngine.UIElements;

// The settings button and window. Every setting is one "settings-section" in the UXML.
public sealed class SettingsView : HudView
{
    private readonly GameSettings _settings;
    private readonly VisualElement _popup;
    private readonly Button _manualButton;
    private readonly Button _automaticButton;
    private readonly Label _trackingHint;
    private readonly VisualElement _startHealthSection;
    private readonly Dictionary<Player, StepperRow> _startHealthRows = new Dictionary<Player, StepperRow>();

    public SettingsView(VisualElement root, GameSession session, GameSettings settings) : base(session)
    {
        _settings = settings;
        _popup = root.Q("settings-popup");
        _manualButton = root.Q<Button>("track-manual-button");
        _automaticButton = root.Q<Button>("track-automatic-button");
        _trackingHint = root.Q<Label>("tracking-hint");
        _startHealthSection = root.Q("start-health-section");
        Button openButton = root.Q<Button>("settings-button");
        Button closeButton = root.Q<Button>("close-settings-button");

        VisualElement rows = root.Q("start-health-rows");
        rows.Clear();
        foreach (Player player in session.Players)
        {
            int number = player.PlayerNumber;
            var row = new StepperRow($"Player {number}", step => settings.SetStartHealth(number, settings.GetStartHealth(number) + step));
            _startHealthRows[player] = row;
            rows.Add(row);
        }

        Bind(() => openButton.clicked += Open, () => openButton.clicked -= Open);
        Bind(() => closeButton.clicked += Close, () => closeButton.clicked -= Close);
        Bind(() => _manualButton.clicked += ChooseManual, () => _manualButton.clicked -= ChooseManual);
        Bind(() => _automaticButton.clicked += ChooseAutomatic, () => _automaticButton.clicked -= ChooseAutomatic);
        Bind(() => settings.OnChanged += Refresh, () => settings.OnChanged -= Refresh);
        Close();
        Refresh();
    }

    private void Open() => _popup.style.display = DisplayStyle.Flex;
    private void Close() => _popup.style.display = DisplayStyle.None;
    private void ChooseManual() => _settings.TrackHeroes = false;
    private void ChooseAutomatic() => _settings.TrackHeroes = true;

    private void Refresh()
    {
        bool isAutomatic = _settings.TrackHeroes;
        _manualButton.EnableInClassList("settings-option--selected", !isAutomatic);
        _automaticButton.EnableInClassList("settings-option--selected", isAutomatic);
        _trackingHint.text = isAutomatic
            ? "The game applies damage, healing and poison to your heroes. Tap the health of a hero to correct it, e.g. after using an item."
            : "You track health and status tokens with your counters. The game tells you what changes.";

        _startHealthSection.style.display = isAutomatic ? DisplayStyle.Flex : DisplayStyle.None;
        foreach (KeyValuePair<Player, StepperRow> entry in _startHealthRows)
            entry.Value.ShowValue(_settings.GetStartHealth(entry.Key.PlayerNumber).ToString());
    }
}
