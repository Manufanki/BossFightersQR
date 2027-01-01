using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The table with seven seats. The players scan (or choose) their hero and class card, enter a
// name and take a seat. The rules of the table live in Party.
public sealed class TableScreen : MenuScreen
{
    // Longest time between touching and releasing a seat in one tap.
    private const float TapSeconds = 0.5f;

    private readonly Party _party;
    private readonly Func<int> _getRank;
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

    // Otherwise the card of the last hero, still in front of the camera, would be entered for the next one.
    private readonly ScannedCodeFilter _scannedCodes = new ScannedCodeFilter();
    private float _seatedByNameTime = float.NegativeInfinity;
    private string _shownHeroClass;
    private string _shownClassClass;
    private bool _isActive;

    public TableScreen(VisualElement root, Party party, Func<int> getRank, HeroCardRegistry heroCards, HeroCardStore learnedCards,
        CardRegistry actionCards, QRCodeReader reader, MenuPopup popup, Action onNext) : base(root, "table-screen")
    {
        _party = party;
        _getRank = getRank;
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
        _name.textEdition.placeholder = Texts.Get("Dein Name?");
        _clearButton = root.Q<Button>("clear-hero-button");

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
        BindClick(root.Q<Button>("table-next-button"), Continue);
        // Reports the name when the players finish typing, not for every letter.
        _name.isDelayed = true;
        Bind(() => _name.RegisterValueChangedCallback(HandleName), () => _name.UnregisterValueChangedCallback(HandleName));
        Bind(() => party.OnChanged += Refresh, () => party.OnChanged -= Refresh);
        Bind(() => popup.OnVisibilityChanged += UpdateScanning, () => popup.OnVisibilityChanged -= UpdateScanning);
        if (reader != null)
        {
            Bind(() => reader.OnQRCodeScanned += HandleCode, () => reader.OnQRCodeScanned -= HandleCode);
            Bind(() => reader.OnCodeSeenWhilePaused += HandleCodeSeenWhilePaused, () => reader.OnCodeSeenWhilePaused -= HandleCodeSeenWhilePaused);
        }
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

    private void HandleCodeSeenWhilePaused(string code) => _scannedCodes.KeepIfStillThere(code, Time.realtimeSinceStartup);

    private void HandleCode(string code)
    {
        if (_scannedCodes.IsNew(code, Time.realtimeSinceStartup))
        {
            ScanSound.Play();
            EnterCard(code);
        }

        // The reader stops after every code.
        UpdateScanning();
    }

    // Enters a scanned card. Unknown codes are learned by asking once.
    public void EnterCard(string code)
    {
        if (_heroCards.TryGet(code, out HeroType hero, out ClassType heroClass) || _learnedCards.TryGet(code, out hero, out heroClass))
        {
            if (hero != HeroType.All)
                _party.SetHero(hero);
            else
                _party.SetClass(heroClass);
            WarnAboutRank(_heroCards.FindFirst(code));
        }
        else if (_actionCards.TryGetCard(code, out CardData card))
        {
            _popup.ShowMessage(Texts.Get("Falsche Karte"), Texts.Format($"„{card.Title}“ ist eine Spielkarte. Scannt hier eure Helden- und Klassenkarte."));
        }
        else
        {
            IEnumerable<MenuPopup.Option> heroes = HeroCatalog.Heroes.Select(type => HeroOption(type, () => _learnedCards.Learn(code, type)));
            IEnumerable<MenuPopup.Option> classes = HeroCatalog.Classes.Select(type => ClassOption(type, () => _learnedCards.Learn(code, type)));
            _popup.Show(Texts.Get("Welche Karte ist das?"), Texts.Format($"Diese Karte kenne ich noch nicht. Ich merke sie mir für das nächste Mal. (Code {code})"),
                heroes.Concat(classes));
        }
    }

    // The rank of the group decides which version of a card counts, not the scanned one.
    private void WarnAboutRank(HeroCardData card)
    {
        if (card != null && card.stars > _getRank())
            _popup.ShowMessage(Texts.Get("Rang zu niedrig"), Texts.Format($"„{card.Title}“ gibt es ab Rang {card.stars}, eure Gruppe hat Rang {_getRank()}. ") +
                Texts.Get("Bis dahin zählen die Werte der Grundkarte. Den Rang könnt ihr bei der Gruppe ändern."));
    }

    private void ChooseHero() => _popup.Show(Texts.Get("Wähle deinen Helden"), null, HeroCatalog.Heroes.Select(type => HeroOption(type)));
    private void ChooseClass() => _popup.Show(Texts.Get("Wähle deine Klasse"), null, HeroCatalog.Classes.Select(type => ClassOption(type)));

    private MenuPopup.Option HeroOption(HeroType type, Action beforehand = null) =>
        new MenuPopup.Option(HeroCatalog.GetName(type), HeroCatalog.GetArtClass(type), () =>
        {
            beforehand?.Invoke();
            _party.SetHero(type);
        });

    private MenuPopup.Option ClassOption(ClassType type, Action beforehand = null) =>
        new MenuPopup.Option(HeroCatalog.GetName(type), HeroCatalog.GetArtClass(type), () =>
        {
            beforehand?.Invoke();
            _party.SetClass(type);
        });

    private void TapSeat(int seat)
    {
        // Tapping the reserved seat ends the text input, which already seats the hero there. The
        // same tap must not pick them up again.
        if (Time.realtimeSinceStartup - _seatedByNameTime < TapSeconds)
            return;

        CommitName();
        if (_party.GetMember(seat) != null && !_party.Draft.IsEmpty)
            _popup.ShowMessage(Texts.Get("Platz besetzt"), Texts.Get("Gebt dem neuen Helden zuerst einen freien Platz oder verwerft ihn mit dem Papierkorb."));
        else if (_party.GetMember(seat) is PartyMember member && _party.CanPickUp != null && !_party.CanPickUp(member))
            _popup.ShowMessage(Texts.Get("Platz besetzt"), Texts.Get("Diesen Helden spielt jemand anderes. In der Lobby könnt ihr ihn übernehmen."));
        else
            _party.TapSeat(seat);
    }

    private void Continue()
    {
        CommitName();
        if (!_party.Draft.IsEmpty)
        {
            _popup.ShowMessage(Texts.Get("Noch nicht fertig"), Texts.Get("Gebt dem neuen Helden einen freien Platz oder verwerft ihn mit dem Papierkorb."));
            return;
        }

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
        SetVisible(_clearButton, !draft.IsEmpty || _party.ChosenSeat.HasValue);
        for (int i = 0; i < _seats.Length; i++)
            _seats[i].Show(_party.GetMember(i), _party.ChosenSeat == i, draft.HasCards);
    }

    private string DescribeNextStep()
    {
        PartyMember draft = _party.Draft;
        if (draft.hero == HeroType.All && draft.heroClass == ClassType.All)
            return Texts.Get("1. Scannt eure Helden- und Klassenkarte ein.\n2. Gebt einen Namen ein.\n3. Wählt einen Sitzplatz.");
        if (draft.hero == HeroType.All)
            return Texts.Get("Jetzt fehlt noch die Heldenkarte.");
        if (draft.heroClass == ClassType.All)
            return Texts.Get("Jetzt fehlt noch die Klassenkarte.");
        return draft.name.Length == 0 ? Texts.Get("Gebt einen Namen ein und wählt einen Sitzplatz.") : Texts.Get("Wählt einen Sitzplatz.");
    }

    private static void ShowCard(VisualElement element, ref string shownClass, string artClass)
    {
        if (shownClass != null)
            element.RemoveFromClassList(shownClass);
        element.AddToClassList(artClass);
        shownClass = artClass;
    }
}
