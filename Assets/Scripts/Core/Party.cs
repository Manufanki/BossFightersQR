using System;
using System.Collections.Generic;
using System.Linq;

// One hero at the table. A class because JsonUtility stores it.
[Serializable]
public class PartyMember
{
    public int seat;
    public string name = string.Empty;
    public HeroType hero;
    public ClassType heroClass;

    // The deck for virtual cards by asset names, see HeroDeck: what stays at home of the action
    // cards, and the loot that comes along. A new hero has all action cards and no loot.
    public List<string> leftOutCards = new List<string>();
    public List<string> loot = new List<string>();

    // All means that this card has not been scanned yet.
    public bool HasCards => hero != HeroType.All && heroClass != ClassType.All;
    public bool IsEmpty => hero == HeroType.All && heroClass == ClassType.All && string.IsNullOrWhiteSpace(name);
}

// The table before a fight: players enter a hero, a class and a name and take a seat. The
// order does not matter: the seat may be chosen first or last. Seats are numbered clockwise
// as seen from above, because the players take their turns clockwise.
public sealed class Party
{
    public const int SeatCount = 7;

    private readonly PartyMember[] _seats = new PartyMember[SeatCount];

    // The hero being entered, who has no seat yet.
    public PartyMember Draft { get; private set; } = new PartyMember();

    // The seat reserved for the draft, or null.
    public int? ChosenSeat { get; private set; }

    public event Action OnChanged;

    public PartyMember GetMember(int seat) => _seats[seat];
    public IReadOnlyList<PartyMember> Members => _seats.Where(member => member != null).ToArray();
    public bool IsEmpty => Members.Count == 0;

    public void SetHero(HeroType hero)
    {
        Draft.hero = hero;
        SeatDraftIfComplete();
        OnChanged?.Invoke();
    }

    public void SetClass(ClassType heroClass)
    {
        Draft.heroClass = heroClass;
        SeatDraftIfComplete();
        OnChanged?.Invoke();
    }

    public void SetName(string name)
    {
        Draft.name = name?.Trim() ?? string.Empty;
        SeatDraftIfComplete();
        OnChanged?.Invoke();
    }

    // A free seat is taken by the draft, or reserved until both cards are known. A tap on a
    // hero picks them up again to change them.
    public void TapSeat(int seat)
    {
        if (_seats[seat] != null)
        {
            // Never drop a half-entered hero without being asked to.
            if (!Draft.IsEmpty)
                return;

            Draft = _seats[seat];
            _seats[seat] = null;
            // Stays open, otherwise the complete hero would sit down again immediately.
            ChosenSeat = null;
        }
        else if (Draft.HasCards)
        {
            Sit(seat);
        }
        else
        {
            ChosenSeat = ChosenSeat == seat ? null : seat;
        }
        OnChanged?.Invoke();
    }

    public void ClearDraft()
    {
        Draft = new PartyMember();
        ChosenSeat = null;
        OnChanged?.Invoke();
    }

    public void Load(IEnumerable<PartyMember> members)
    {
        Array.Clear(_seats, 0, SeatCount);
        foreach (PartyMember member in members)
            if (member.seat >= 0 && member.seat < SeatCount && member.HasCards)
                _seats[member.seat] = member;
        Draft = new PartyMember();
        ChosenSeat = null;
        OnChanged?.Invoke();
    }

    // The rank of the group decides which of the cards the heroes use. Without the cards, the
    // players have to set their health in the settings.
    public List<Player> CreatePlayers(int rank = 0, HeroCardRegistry cards = null) =>
        Members.Select((member, index) => CreatePlayer(member, index + 1, rank, cards)).ToList();

    private static Player CreatePlayer(PartyMember member, int number, int rank, HeroCardRegistry cards)
    {
        var player = new Player(number, member.name, member.hero, member.heroClass, member.seat);
        HeroCardData hero = cards?.GetCard(member.hero, rank);
        HeroCardData heroClass = cards?.GetCard(member.heroClass, rank);
        if (hero != null && heroClass != null)
            player.UseCards(hero, heroClass);
        return player;
    }

    private void SeatDraftIfComplete()
    {
        if (ChosenSeat.HasValue && Draft.HasCards && !string.IsNullOrWhiteSpace(Draft.name))
            Sit(ChosenSeat.Value);
    }

    private void Sit(int seat)
    {
        Draft.seat = seat;
        _seats[seat] = Draft;
        Draft = new PartyMember();
        ChosenSeat = null;
    }
}
