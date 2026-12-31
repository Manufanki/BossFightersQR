using System;
using System.Collections.Generic;
using System.Linq;

// How a hero puts their deck together: their action cards (hero and class) plus at most one loot
// card of every star the group has reached. There is one copy of every loot card in the box.
public static class HeroDeck
{
    public const int SmallestDeck = 20;

    public static List<CardData> GetActionCards(IEnumerable<CardData> cards, PartyMember member) => cards.Where(card => card != null && !card.isItem && card.lootStars == 0
            && (card.heroType != HeroType.All && card.heroType == member.hero && card.classType == ClassType.All
                || card.classType != ClassType.All && card.classType == member.heroClass && card.heroType == HeroType.All))
        .OrderBy(card => card.heroType == HeroType.All).ThenBy(card => card.cardName, StringComparer.Ordinal).ToList();

    public static List<CardData> GetLoot(IEnumerable<CardData> cards, int stars) =>
        cards.Where(card => card != null && card.lootStars == stars && stars > 0).OrderBy(card => card.cardName, StringComparer.Ordinal).ToList();

    public static bool Contains(PartyMember member, CardData card) =>
        card.lootStars > 0 ? member.loot.Contains(card.name) : !member.leftOutCards.Contains(card.name);

    // The other hero whose deck has this loot card, or null.
    public static PartyMember FindOwner(CardData card, PartyMember member, IEnumerable<PartyMember> party) =>
        card.lootStars == 0 ? null : party.FirstOrDefault(other => other != member && other.loot.Contains(card.name));

    // Adds or removes the card. A loot card takes the place of the one with the same stars.
    // Returns false if another hero has it.
    public static bool Toggle(PartyMember member, CardData card, IEnumerable<CardData> cards, IEnumerable<PartyMember> party)
    {
        if (card.lootStars == 0)
        {
            if (!member.leftOutCards.Remove(card.name))
                member.leftOutCards.Add(card.name);
            return true;
        }

        if (member.loot.Remove(card.name))
            return true;
        if (FindOwner(card, member, party) != null)
            return false;

        foreach (CardData other in GetLoot(cards, card.lootStars))
            member.loot.Remove(other.name);
        member.loot.Add(card.name);
        return true;
    }

    // Loot above the rank of the group stays in the box, for example after the rank was lowered.
    public static List<CardData> Build(PartyMember member, IReadOnlyCollection<CardData> cards, int rank)
    {
        List<CardData> deck = GetActionCards(cards, member).Where(card => Contains(member, card)).ToList();
        for (int stars = 1; stars <= rank; stars++)
            if (GetLoot(cards, stars).Find(card => Contains(member, card)) is CardData loot)
                deck.Add(loot);
        return deck;
    }

    public static bool IsBigEnough(IReadOnlyCollection<CardData> deck) => deck.Count >= SmallestDeck;
}
