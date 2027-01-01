using System;
using UnityEngine.UIElements;

// The online lobby of a group: the code for the others, who plays which hero with which cards, and
// the way to the next fight.
public sealed class LobbyScreen : MenuScreen
{
    private readonly MenuPopup _popup;
    private readonly Action<PartyMember> _onDeck;
    private readonly Label _name;
    private readonly Label _star;
    private readonly Label _code;
    private readonly Label _status;
    private readonly VisualElement _content;
    private readonly VisualElement _heroes;
    private readonly Button _inviteButton;
    private readonly Button _tableButton;
    private readonly Button _nextButton;
    private readonly StepperRow _rank;

    private OnlineLobby _lobby;

    public LobbyScreen(VisualElement root, MenuPopup popup, Action onLeave, Action onTable, Action<PartyMember> onDeck, Action onNext, Action onFight)
        : base(root, "lobby-screen")
    {
        _popup = popup;
        _onDeck = onDeck;
        _name = root.Q<Label>("lobby-name");
        _star = root.Q<Label>("lobby-rank-star");
        _code = root.Q<Label>("lobby-code");
        _status = root.Q<Label>("lobby-status");
        _content = root.Q("lobby-content");
        _heroes = root.Q("lobby-heroes");
        _inviteButton = root.Q<Button>("lobby-invite-button");
        _tableButton = root.Q<Button>("lobby-table-button");
        _nextButton = root.Q<Button>("lobby-next-button");

        VisualElement rankRow = root.Q("lobby-rank-row");
        rankRow.Clear();
        _rank = new StepperRow(Texts.Get("Rang"), ChangeRank);
        rankRow.Add(_rank);

        BindClick(root.Q<Button>("lobby-leave-button"), onLeave);
        BindClick(_inviteButton, Invite);
        BindClick(_tableButton, onTable);
        BindClick(_nextButton, () => (_lobby.State.Fight != null ? onFight : onNext)());
    }

    public void Refresh(OnlineLobby lobby)
    {
        _lobby = lobby;
        LobbyState state = lobby.State;
        bool isFighting = state.Fight != null;
        _name.text = lobby.IsOpen ? state.Group.name : Texts.Get("Online-Lobby");
        _star.text = state.Group.rank.ToString();
        _rank.ShowValue(state.Group.rank.ToString());
        _rank.SetEnabled(!isFighting);
        _code.text = lobby.Code;
        _status.text = Describe();
        SetVisible(_star, lobby.IsOpen);
        SetVisible(_content, lobby.IsOpen);
        SetVisible(_nextButton, lobby.IsOpen && state.Group.members.Count > 0);
        _nextButton.text = isFighting ? Texts.Get("Zum Kampf") : Texts.Get("Boss wählen");
        SetVisible(_tableButton, !isFighting);

        _heroes.Clear();
        foreach (PartyMember member in state.Group.members)
            _heroes.Add(CreateRow(member, isFighting));
    }

    private string Describe()
    {
        if (_lobby.Error == LobbyErrors.UnknownCode)
            return Texts.Format($"Die Lobby {_lobby.Code} gibt es nicht. Prüft den Code, oder gründet eine neue.");
        if (_lobby.Error.Length > 0)
            return Texts.Get("Keine Verbindung. Ich versuche es weiter ...");
        if (!_lobby.IsOpen)
            return Texts.Get("Verbinde ...");
        if (_lobby.State.Fight != null)
            return Texts.Get("Der Kampf läuft. Ihr könnt jederzeit wieder einsteigen.");
        if (_lobby.State.Group.members.Count == 0)
            return Texts.Get("Ladet die anderen ein und nehmt Platz am Tisch.");
        return _lobby.State.Group.members.Exists(member => _lobby.IsMine(member.seat))
            ? Texts.Get("Freie Helden spielt, wer den Kampf startet.")
            : Texts.Get("Welcher Held bist du? Wähle einen freien, oder nimm selbst Platz am Tisch.");
    }

    private VisualElement CreateRow(PartyMember member, bool isFighting)
    {
        bool isMine = _lobby.IsMine(member.seat);
        string owner = _lobby.State.GetOwner(member.seat);
        var row = new VisualElement { name = "lobby-hero" };
        row.AddToClassList("group-row");
        row.AddToClassList("lobby-hero");
        row.EnableInClassList("group-row--active", isMine);

        var picture = new VisualElement();
        picture.AddToClassList("lobby-hero-picture");
        picture.AddToClassList(HeroCatalog.GetArtClass(member.hero));
        row.Add(picture);

        var text = new VisualElement();
        text.AddToClassList("group-text");
        text.Add(CreateLabel(GetName(member), "group-name"));
        string cards = member.usesPrintedCards ? Texts.Get("echte Karten") : Texts.Get("virtuelle Karten");
        text.Add(CreateLabel(isMine ? Texts.Format($"Du spielst mit: {cards}") : owner == null ? Texts.Get("Noch frei") : Texts.Format($"Spielt mit: {cards}"), "group-members"));
        row.Add(text);

        var buttons = new VisualElement();
        buttons.AddToClassList("lobby-hero-buttons");
        row.Add(buttons);
        if (!isMine)
            buttons.Add(owner == null
                ? CreateButton("lobby-claim-button", Texts.Get("Das bin ich"), () => Claim(member))
                : CreateButton("lobby-claim-button", Texts.In("Held", "Übernehmen"), () => AskToClaim(member)));
        else if (!isFighting)
        {
            buttons.Add(CreateButton("lobby-cards-button", member.usesPrintedCards ? Texts.Get("Virtuelle Karten") : Texts.Get("Echte Karten"), () => ChangeCards(member)));
            if (!member.usesPrintedCards)
                buttons.Add(CreateButton("lobby-deck-button", Texts.Get("Deck"), () => _onDeck(member)));
        }
        return row;
    }

    private void Claim(PartyMember member) => _lobby.Send(LobbyEntryKind.Claim, new LobbySeat { seat = member.seat });

    private void AskToClaim(PartyMember member) => _popup.Show(Texts.Format($"{GetName(member)} übernehmen?"),
        Texts.Get("Ein anderes Gerät spielt diesen Helden. Danach spielst du ihn und siehst seine Karten. Das hilft, wenn jemand das Gerät wechselt oder gehen muss."),
        new[] { new MenuPopup.Option(Texts.In("Held", "Übernehmen"), HeroCatalog.GetArtClass(member.hero), () => Claim(member)) });

    private void ChangeCards(PartyMember member)
    {
        PartyMember changed = member.Copy();
        changed.usesPrintedCards = !member.usesPrintedCards;
        _lobby.Send(LobbyEntryKind.Hero, changed);
    }

    private void ChangeRank(int step)
    {
        HeroGroup group = _lobby.State.Group;
        _lobby.Send(LobbyEntryKind.Details, new LobbyDetails { name = group.name, rank = Math.Max(0, Math.Min(HeroGroup.MaxRank, group.rank + step)) });
    }

    private void Invite()
    {
        if (LobbyLink.Share(_lobby.Code))
            _popup.ShowMessage(Texts.Get("Link kopiert"), Texts.Format($"Schickt ihn euren Mitspielern. Wer das Spiel schon offen hat, gibt bei „Gruppen“ den Code {_lobby.Code} ein."));
    }

    private static string GetName(PartyMember member) =>
        string.IsNullOrWhiteSpace(member.name) ? GameText.GetName(member.hero, member.heroClass) : member.name;

    private static Label CreateLabel(string text, string className)
    {
        var label = new Label(text);
        label.AddToClassList(className);
        return label;
    }

    private static Button CreateButton(string name, string text, Action onClick)
    {
        var button = new Button(onClick) { name = name, text = text };
        button.AddToClassList("lobby-hero-button");
        return button;
    }
}
