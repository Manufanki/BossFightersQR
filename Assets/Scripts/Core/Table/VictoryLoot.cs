using System;
using System.Collections.Generic;
using System.Linq;

// The cards a group gets with a higher rank: the loot with the new stars and new items. With
// virtual cards every hero may take one loot card of each star into their deck right away.
public sealed class VictoryLoot
{
    private readonly Action _save;

    public IReadOnlyList<int> Stars { get; }
    public IReadOnlyList<CardData> Cards { get; }
    public IReadOnlyList<CardData> Items { get; }

    // The heroes who may choose. Empty if the group plays with printed cards.
    public IReadOnlyList<PartyMember> Members { get; }

    public bool IsEmpty => Cards.Count == 0 && Items.Count == 0;
    public bool CanChoose => Members.Count > 0 && Cards.Count > 0;

    public VictoryLoot(IReadOnlyCollection<CardData> cards, int oldRank, int newRank, IReadOnlyList<PartyMember> members, Action save)
    {
        _save = save;
        Members = members ?? Array.Empty<PartyMember>();
        Cards = Enumerable.Range(oldRank + 1, Math.Max(0, newRank - oldRank)).SelectMany(stars => HeroDeck.GetLoot(cards, stars)).ToList();
        Stars = Cards.Select(card => card.lootStars).Distinct().ToList();
        Items = cards.Where(card => card != null && card.isItem && card.fromRank > oldRank && card.fromRank <= newRank)
            .OrderBy(card => card.fromRank).ThenBy(card => card.cardName, StringComparer.Ordinal).ToList();
    }

    public int CountChosen(PartyMember member) => Cards.Count(card => HeroDeck.Contains(member, card));

    // Takes the card or puts it back. Returns false if another hero has it.
    public bool Choose(PartyMember member, CardData card)
    {
        if (!Cards.Contains(card) || !HeroDeck.Toggle(member, card, Cards, Members))
            return false;

        _save?.Invoke();
        return true;
    }
}
