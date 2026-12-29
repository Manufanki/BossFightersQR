using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The table with seven seats. The players scan (or choose) their hero and class card, enter a
// name and take a seat. The rules of the table live in Party.
public sealed class TableScreen : MenuScreen
{
    // A card counts as put away when it was not seen for this long. Otherwise the card of the
    // last hero, still in front of the camera, would be entered for the next one.
    private const float CardGoneSeconds = 2f;

    // Longest time between touching and releasing a seat in one tap.
    private const float TapSeconds = 0.5f;

    private readonly Party _party;
    private readonly PartyStore _store;
    private readonly HeroCardRegistry _heroCards;
    private readonly HeroCardStore _learnedCards;
    private readonly CardRegistry _actionCards;
    private readonly QRCodeReader _reader;
    private readonly MenuPopup _popup;
    private readonly Action _onNext;

    private readonly SeatView[] _seats = new SeatView[Party.SeatCount];
    private readonly Label _hint;
    private readonly Button _heroButton;
    private readonly Button _classButton;
    private readonly VisualElement _heroArt;
    private readonly VisualElement _classArt;
    private readonly TextField _name;
    private readonly Button _clearButton;
    private readonly Button _restoreButton;
    private readonly Button _nextButton;

    private string _lastCode;
    private float _lastCodeTime;
    private float _seatedByNameTime = float.NegativeInfinity;
    private string _shownHeroClass;
    private string _shownClassClass;
    private bool _isActive;

    public TableScreen(VisualElement root, Party party, PartyStore store, HeroCardRegistry heroCards, HeroCardStore learnedCards,
        CardRegistry actionCards, QRCodeReader reader, MenuPopup popup, Action onNext) : base(root, "table-screen")
    {
        _party = party;
        _store = store;
        _heroCards = heroCards;
        _learnedCards = learnedCards;
        _actionCards = actionCards;
        _reader = reader;
        _popup = popup;
        _onNext = onNext;

        _hint = root.Q<Label>("table-hint");
        _heroButton = root.Q<Button>("hero-card-button");
        _classButton = root.Q<Button>("class-card-button");
        _heroArt = root.Q("hero-card-art");
        _classArt = root.Q("class-card-art");
        _name = root.Q<TextField>("player-name-input");
        _name.textEdition.placeholder = "Dein Name?";
        _clearButton = root.Q<Button>("clear-hero-button");
        _restoreButton = root.Q<Button>("restore-party-button");
        _nextButton = root.Q<Button>("table-next-button");

        VisualElement seats = root.Q("seats");
        seats.Clear();
        for (int i = 0; i < Party.SeatCount; i++)
        {
            int seat = i;
            _seats[i] = new SeatView(seat, () => TapSeat(seat));
            seats.Add(_seats[i]);
        }

        BindClick(_heroButton, ChooseHero);
        BindClick(_classButton, ChooseClass);
        BindClick(_clearButton, party.ClearDraft);
        BindClick(_restoreButton, RestoreParty);
        BindClick(_nextButton, Continue);
        // Reports the name when the players finish typing, not for every letter.
        _name.isDelayed = true;
        Bind(() => _name.RegisterValueChangedCallback(HandleName), () => _name.UnregisterValueChangedCallback(HandleName));
        Bind(() => party.OnChanged += Refresh, () => party.OnChanged -= Refresh);
        Bind(() => popup.OnVisibilityChanged += UpdateScanning, () => popup.OnVisibilityChanged -= UpdateScanning);
        if (reader != null)
            Bind(() => reader.OnQRCodeScanned += HandleCode, () => reader.OnQRCodeScanned -= HandleCode);
        Refresh();
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        _isActive = isActive;
        UpdateScanning();
    }

    private void UpdateScanning()
    {
        if (_reader != null)
            _reader.SetScanningEnabled(_isActive && !_popup.IsOpen);
    }

    private void HandleName(ChangeEvent<string> change)
    {
        int count = _party.Members.Count;
        _party.SetName(change.newValue);
        if (_party.Members.Count > count)
            _seatedByNameTime = Time.realtimeSinceStartup;
    }

    private void HandleCode(string code)
    {
        float now = Time.realtimeSinceStartup;
        bool isStillThere = code == _lastCode && now - _lastCodeTime < CardGoneSeconds;
        _lastCode = code;
        _lastCodeTime = now;
        if (!isStillThere)
            EnterCard(code);

        // The reader stops after every code.
        UpdateScanning();
    }

    // Enters a scanned card. Unknown codes are learned by asking once.
    public void EnterCard(string code)
    {
        if (_heroCards.TryGet(code, out HeroType hero, out ClassType heroClass) || _learnedCards.TryGet(code, out hero, out heroClass))
        {
            bool isUpgraded = _heroCards.IsUpgrade(code);
            if (hero != HeroType.All)
                _party.SetHero(hero, isUpgraded);
            else
                _party.SetClass(heroClass, isUpgraded);
        }
        else if (_actionCards.TryGetCard(code, out CardData card))
        {
            _popup.ShowMessage("Falsche Karte", $"„{card.cardName}“ ist eine Spielkarte. Scannt hier eure Helden- und Klassenkarte.");
        }
        else
        {
            IEnumerable<MenuPopup.Option> heroes = HeroCatalog.Heroes.Select(type => HeroOption(type, () => _learnedCards.Learn(code, type)));
            IEnumerable<MenuPopup.Option> classes = HeroCatalog.Classes.Select(type => ClassOption(type, () => _learnedCards.Learn(code, type)));
            _popup.Show("Welche Karte ist das?", $"Diese Karte kenne ich noch nicht. Ich merke sie mir für das nächste Mal. (Code {code})",
                heroes.Concat(classes));
        }
    }

    private void ChooseHero() => _popup.Show("Wähle deinen Helden", null, WithUpgrades(HeroCatalog.Heroes, HeroOption));
    private void ChooseClass() => _popup.Show("Wähle deine Klasse", null, WithUpgrades(HeroCatalog.Classes, ClassOption));

    // All basic cards, then all upgrades.
    private static IEnumerable<MenuPopup.Option> WithUpgrades<T>(IReadOnlyList<T> types, Func<T, Action, bool, MenuPopup.Option> createOption) =>
        types.Select(type => createOption(type, null, false)).Concat(types.Select(type => createOption(type, null, true)));

    private MenuPopup.Option HeroOption(HeroType type, Action beforehand, bool isUpgraded = false) =>
        new MenuPopup.Option(GetOptionText(HeroCatalog.GetName(type), isUpgraded), HeroCatalog.GetArtClass(type), () =>
        {
            beforehand?.Invoke();
            _party.SetHero(type, isUpgraded);
        });

    private MenuPopup.Option ClassOption(ClassType type, Action beforehand, bool isUpgraded = false) =>
        new MenuPopup.Option(GetOptionText(HeroCatalog.GetName(type), isUpgraded), HeroCatalog.GetArtClass(type), () =>
        {
            beforehand?.Invoke();
            _party.SetClass(type, isUpgraded);
        });

    private static string GetOptionText(string name, bool isUpgraded) => isUpgraded ? $"{name} +" : name;

    private void TapSeat(int seat)
    {
        // Tapping the reserved seat ends the text input, which already seats the hero there. The
        // same tap must not pick them up again.
        if (Time.realtimeSinceStartup - _seatedByNameTime < TapSeconds)
            return;

        CommitName();
        if (_party.GetMember(seat) != null && !_party.Draft.IsEmpty)
            _popup.ShowMessage("Platz besetzt", "Gebt dem neuen Helden zuerst einen freien Platz oder verwerft ihn mit dem Papierkorb.");
        else
            _party.TapSeat(seat);
    }

    private void RestoreParty() => _store.LoadInto(_party);

    private void Continue()
    {
        CommitName();
        if (!_party.Draft.IsEmpty)
        {
            _popup.ShowMessage("Noch nicht fertig", "Gebt dem neuen Helden einen freien Platz oder verwerft ihn mit dem Papierkorb.");
            return;
        }
        if (_party.IsEmpty)
        {
            _popup.ShowMessage("Der Tisch ist leer", "Mindestens ein Held muss Platz nehmen.");
            return;
        }

        _store.Save(_party);
        _onNext();
    }

    // A tap on a button does not always end the text input first, e.g. on phones.
    private void CommitName()
    {
        string typed = _name.text.Trim();
        if (typed != _party.Draft.name)
            _party.SetName(typed);
    }

    private void Refresh()
    {
        PartyMember draft = _party.Draft;
        ShowCard(_heroArt, ref _shownHeroClass, draft.hero == HeroType.All ? "art-qr" : HeroCatalog.GetArtClass(draft.hero));
        ShowCard(_classArt, ref _shownClassClass, draft.heroClass == ClassType.All ? "art-qr" : HeroCatalog.GetArtClass(draft.heroClass));
        _name.SetValueWithoutNotify(draft.name);
        _hint.text = DescribeNextStep();
        SetVisible(_restoreButton, _party.IsEmpty && _store.HasParty);
        SetVisible(_clearButton, !draft.IsEmpty || _party.ChosenSeat.HasValue);
        _nextButton.EnableInClassList("icon-button--inactive", _party.IsEmpty);
        for (int i = 0; i < _seats.Length; i++)
            _seats[i].Show(_party.GetMember(i), _party.ChosenSeat == i, draft.HasCards);
    }

    private string DescribeNextStep()
    {
        PartyMember draft = _party.Draft;
        if (draft.hero == HeroType.All && draft.heroClass == ClassType.All)
            return "1. Scannt eure Helden- und Klassenkarte ein.\n2. Gebt einen Namen ein.\n3. Wählt einen Sitzplatz.";
        if (draft.hero == HeroType.All)
            return "Jetzt fehlt noch die Heldenkarte.";
        if (draft.heroClass == ClassType.All)
            return "Jetzt fehlt noch die Klassenkarte.";
        return draft.name.Length == 0 ? "Gebt einen Namen ein und wählt einen Sitzplatz." : "Wählt einen Sitzplatz.";
    }

    private static void ShowCard(VisualElement element, ref string shownClass, string artClass)
    {
        if (shownClass != null)
            element.RemoveFromClassList(shownClass);
        element.AddToClassList(artClass);
        shownClass = artClass;
    }
}
