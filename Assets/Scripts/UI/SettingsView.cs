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
    private readonly bool _isOnlineFight;
    private readonly VisualElement _popup;
    private readonly Label _cardsHint;
    private readonly Button _trackManually;
    private readonly Label _trackingHint;
    private readonly Label _messagesHint;
    private readonly Label _cameraHint;
    private readonly List<Action> _choiceRefreshers = new List<Action>();
    private readonly VisualElement _startHealthSection;
    private readonly VisualElement _rows;
    private readonly Dictionary<int, StepperRow> _startHealthRows = new Dictionary<int, StepperRow>();

    // The players at the table may change between two visits of the window.
    public SettingsView(VisualElement root, GameSettings settings, Func<IReadOnlyList<Player>> getPlayers, bool isOnlineFight = false, Action<Language> onLanguage = null)
    {
        _settings = settings;
        _getPlayers = getPlayers;
        _popup = root.Q("settings-popup");
        _cardsHint = root.Q<Label>("cards-hint");
        _trackManually = root.Q<Button>("track-manual-button");
        _trackingHint = root.Q<Label>("tracking-hint");
        _messagesHint = root.Q<Label>("messages-hint");
        _cameraHint = root.Q<Label>("camera-hint");
        _startHealthSection = root.Q("start-health-section");
        _rows = root.Q("start-health-rows");

        // The lobby and whoever started the fight have already decided these for everybody.
        _isOnlineFight = isOnlineFight;
        foreach (string section in new[] { "cards-section", "tracking-section", "messages-section" })
            SetVisible(root.Q(section), !isOnlineFight);

        BindClick(root.Q<Button>("settings-button"), Open);
        BindClick(root.Q<Button>("close-settings-button"), Close);
        BindChoice(root, "cards-printed-button", "cards-virtual-button", () => settings.VirtualCards, value => settings.VirtualCards = value);
        BindChoice(root, "track-manual-button", "track-automatic-button", () => settings.TrackHeroes || settings.VirtualCards, value => settings.TrackHeroes = value);
        BindChoice(root, "messages-all-button", "messages-necessary-button", () => settings.OnlyNecessaryMessages, value => settings.OnlyNecessaryMessages = value);
        BindChoice(root, "camera-hide-button", "camera-show-button", () => settings.ShowCameraPicture, value => settings.ShowCameraPicture = value);
        // The texts of a running fight are already written, so only the menu offers it.
        SetVisible(root.Q("language-section"), onLanguage != null);
        BindChoice(root, "language-german-button", "language-english-button", () => Texts.Language == Language.English,
            isEnglish => onLanguage?.Invoke(isEnglish ? Language.English : Language.German));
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

    // Two buttons for a setting that is either off or on.
    private void BindChoice(VisualElement root, string offName, string onName, Func<bool> read, Action<bool> write)
    {
        Button off = root.Q<Button>(offName), on = root.Q<Button>(onName);
        BindClick(off, () => write(false));
        BindClick(on, () => write(true));
        _choiceRefreshers.Add(() =>
        {
            off.EnableInClassList("settings-option--selected", !read());
            on.EnableInClassList("settings-option--selected", read());
        });
    }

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
        bool isVirtual = _settings.VirtualCards, isAutomatic = _settings.TrackHeroes || isVirtual;
        foreach (Action refresh in _choiceRefreshers)
            refresh();
        _cardsHint.text = isVirtual
            ? Texts.Get("Vor jedem Kampf stellt ihr eure Decks zusammen. Im Kampf spielt ihr die Karten auf dem Bildschirm. Gilt ab dem nächsten Kampf.")
            : Texts.Get("Ihr spielt mit euren gedruckten Karten und zeigt sie der Kamera. Gilt ab dem nächsten Kampf.");
        _trackManually.SetEnabled(!isVirtual);
        _trackingHint.text = isVirtual
            ? Texts.Get("Mit virtuellen Karten zählt immer das Spiel. Tippt im Kampf auf die Lebenspunkte eines Helden, um sie zu korrigieren.")
            : isAutomatic
            ? Texts.Get("Das Spiel verrechnet Schaden, Heilung und Gift eurer Helden. Tippt im Kampf auf die Lebenspunkte eines Helden, um sie zu korrigieren, zum Beispiel nach einem Gegenstand.")
            : Texts.Get("Ihr verfolgt Lebenspunkte und Statusmarken mit euren Zählern. Das Spiel sagt euch, was sich ändert.");

        _messagesHint.text = _settings.OnlyNecessaryMessages
            ? Texts.Get("Ihr seht nur, was ihr am Tisch tun müsst, sowie Fähigkeiten und Treffer des Bosses. Was der Bildschirm ohnehin zeigt, läuft ohne Bestätigung ab.")
            : Texts.Get("Jede Phase und jede Wirkung einer Karte wird erklärt. Einfache Hinweise zu Karten bestätigt ihr auch, indem ihr die nächste Karte zeigt.");
        _cameraHint.text = _settings.ShowCameraPicture
            ? Texts.Get("Das Bild hilft beim Zielen.")
            : Texts.Get("Karten werden trotzdem gescannt, ein Ton bestätigt jede erkannte Karte. Das Kamerafeld erscheint nur, wenn ihr die Kamera starten müsst.");

        SetVisible(_startHealthSection, !_isOnlineFight && isAutomatic && _startHealthRows.Count > 0);
        foreach (KeyValuePair<int, StepperRow> entry in _startHealthRows)
            entry.Value.ShowValue(_settings.GetStartHealth(entry.Key).ToString());
    }
}
