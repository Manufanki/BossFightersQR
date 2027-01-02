using System.Collections.Generic;
using UnityEngine;

// What the menu asks the fight scene to play. It stays set after the fight, so the menu can
// return to the same table and campaign. Null if the fight scene was opened directly; the
// fight then uses the Inspector data.
public sealed class FightRequest
{
    public static FightRequest Current { get; set; }

    public Party Party;

    // The group that gets the victory. Empty for a table without a group.
    public string GroupId;

    // The rank of the group before the fight and the cards it chooses from.
    public int Rank;
    public HeroCardRegistry HeroCards;

    // The virtual deck of every member of the party, or null if the heroes play with printed cards.
    public IReadOnlyList<IReadOnlyList<CardData>> Decks;

    // What the heroes take along. Null: the items of their rank. A campaign knows its own.
    public IReadOnlyList<CardData> Items;

    // Only if several devices play together. The lobby then knows party, rank and decks.
    public OnlineLobby Lobby;
    public LobbyFight OnlineFight;

    public CampaignData Campaign;
    public BossData Boss;
    public Difficulty Difficulty;

    // A fight to try out a boss of the players. It changes nothing for the group, and the editor
    // opens again afterwards.
    public bool IsTrial;

    // The own card to try out in a trial: loot starts on the hand of the first hero, an item lies on
    // the table.
    public CardData TestCard;

    // A stage of a campaign of the players. It decides about rank, decks and loot.
    public CampaignRun Run;
    public int Stage;
    public bool IsWon;

    // Where the campaign editor goes on after trying out a boss.
    public CampaignPlace Place;
    public bool IsStageTrial;

    // Static fields survive entering Play Mode without a domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Current = null;
}
