using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A fight of a lobby: how it began and every move that counts.
public sealed class LobbyFight
{
    public readonly struct Move
    {
        public readonly FightMove Value;

        // The seats the sender played at that moment.
        public readonly IReadOnlyCollection<int> Seats;

        public Move(FightMove value, IReadOnlyCollection<int> seats)
        {
            Value = value;
            Seats = seats;
        }
    }

    // The number of its line in the log.
    public int Id;
    public LobbyFightStart Start;
    public int Rank;
    public IReadOnlyList<PartyMember> Members;
    public readonly List<Move> Moves = new List<Move>();
}

// What the log of a lobby says: group, heroes, who plays them, and the running fight. Every device
// reads the same lines in the same order, so all of them agree. Lines that came too late or are not
// allowed change nothing.
public sealed class LobbyState
{
    private readonly Dictionary<int, string> _owners = new Dictionary<int, string>();

    // A copy of the group with its heroes, rank and victories.
    public HeroGroup Group { get; } = new HeroGroup();
    public LobbyFight Fight { get; private set; }

    // Null if nobody plays this hero yet.
    public string GetOwner(int seat) => _owners.TryGetValue(seat, out string owner) ? owner : null;
    public bool IsPlayedBy(int seat, string member) => GetOwner(seat) == member;

    // Free heroes may be changed by everybody.
    public bool CanChange(int seat, string member) => GetOwner(seat) == null || IsPlayedBy(seat, member);

    public void Apply(LobbyEntry entry)
    {
        try
        {
            Read(entry);
        }
        catch (ArgumentException)
        {
            // Not JSON: nobody can read it, so it changes nothing for anybody.
        }
    }

    private void Read(LobbyEntry entry)
    {
        switch (entry.kind)
        {
            case LobbyEntryKind.Move:
                AddMove(entry);
                break;
            case LobbyEntryKind.Claim:
                // Also in a fight, for a player who changes their device or had to leave.
                int claimed = Parse<LobbySeat>(entry).seat;
                if (FindMember(claimed) != null)
                    _owners[claimed] = entry.sender;
                break;
            case LobbyEntryKind.Finish:
                LobbyFightEnd end = Parse<LobbyFightEnd>(entry);
                if (Fight == null || Fight.Id != end.fight)
                    break;
                if (end.isVictory)
                    Group.RecordVictory(Fight.Start.boss, Fight.Start.bossRank, Fight.Start.difficulty);
                Fight = null;
                break;
            default:
                // The table stays as it is during a fight.
                if (Fight == null)
                    ReadPreparation(entry);
                break;
        }
    }

    private void ReadPreparation(LobbyEntry entry)
    {
        switch (entry.kind)
        {
            case LobbyEntryKind.Group:
                // Only the founder writes this, as the first line.
                if (entry.index != 1)
                    break;
                HeroGroup group = Parse<HeroGroup>(entry);
                Group.id = group.id;
                Group.name = group.name;
                Group.SetRank(group.rank);
                Group.victories = group.victories;
                Group.members = group.members.Where(IsValid).GroupBy(member => member.seat).Select(seat => seat.First()).OrderBy(member => member.seat).ToList();
                break;
            case LobbyEntryKind.Details:
                LobbyDetails details = Parse<LobbyDetails>(entry);
                Group.name = details.name;
                Group.SetRank(details.rank);
                break;
            case LobbyEntryKind.Hero:
                PartyMember hero = Parse<PartyMember>(entry);
                if (!IsValid(hero) || !CanChange(hero.seat, entry.sender))
                    break;
                // There is one copy of every loot card, and the others were faster.
                hero.loot.RemoveAll(card => Group.members.Exists(other => other.seat != hero.seat && other.loot.Contains(card)));
                RemoveMember(hero.seat);
                Group.members.Add(hero);
                Group.members.Sort((a, b) => a.seat.CompareTo(b.seat));
                _owners[hero.seat] = entry.sender;
                break;
            case LobbyEntryKind.Remove:
                int seat = Parse<LobbySeat>(entry).seat;
                if (!CanChange(seat, entry.sender))
                    break;
                RemoveMember(seat);
                _owners.Remove(seat);
                break;
            case LobbyEntryKind.Start:
                Start(entry);
                break;
        }
    }

    // Whoever starts the fight also plays the heroes nobody else wants.
    private void Start(LobbyEntry entry)
    {
        LobbyFightStart start = Parse<LobbyFightStart>(entry);
        if (Group.members.Count == 0 || string.IsNullOrEmpty(start.boss))
            return;

        foreach (PartyMember member in Group.members.Where(member => GetOwner(member.seat) == null))
            _owners[member.seat] = entry.sender;
        Fight = new LobbyFight { Id = entry.index, Start = start, Rank = Group.rank, Members = Group.members.ToList() };
    }

    private void AddMove(LobbyEntry entry)
    {
        if (Fight == null)
            return;

        // Two players tapped at the same time: only the first one saw what they answered.
        FightMove move = Parse<FightMove>(entry);
        if (move.step == Fight.Moves.Count)
            Fight.Moves.Add(new LobbyFight.Move(move, _owners.Where(owner => owner.Value == entry.sender).Select(owner => owner.Key).ToArray()));
    }

    private PartyMember FindMember(int seat) => Group.members.Find(member => member.seat == seat);
    private void RemoveMember(int seat) => Group.members.RemoveAll(member => member.seat == seat);
    private static bool IsValid(PartyMember member) => member.seat >= 0 && member.seat < Party.SeatCount && member.HasCards;
    private static T Parse<T>(LobbyEntry entry) where T : class => JsonUtility.FromJson<T>(entry.data) ?? throw new ArgumentException(entry.kind);
}
