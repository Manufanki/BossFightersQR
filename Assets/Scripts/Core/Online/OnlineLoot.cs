using System;
using System.Collections.Generic;
using System.Linq;

// The chest after an online fight. Everybody chooses for their own heroes, and the lobby tells the
// others. Should two players take the same card at once, the faster one gets it.
public static class OnlineLoot
{
    public static VictoryLoot Create(IReadOnlyCollection<CardData> cards, OnlineLobby lobby, LobbyFight fight)
    {
        List<PartyMember> mine = fight.Members.Where(member => !member.usesPrintedCards && lobby.IsMine(member.seat))
            .Select(member => member.Copy()).ToList();

        IEnumerable<PartyMember> GetOthers() => lobby.State.Group.members.Where(other => mine.All(member => member.seat != other.seat));

        void TakeOver()
        {
            // Our own choice is newer until it is sent.
            if (lobby.IsSending || lobby.State.Fight != null)
                return;
            foreach (PartyMember member in mine)
                if (lobby.State.Group.members.Find(other => other.seat == member.seat) is PartyMember known)
                    member.loot = known.loot.ToList();
        }

        return new VictoryLoot(cards, fight.Rank, Math.Max(fight.Rank, fight.Start.bossRank), mine,
            member => lobby.Send(LobbyEntryKind.Hero, member), GetOthers, TakeOver);
    }
}
