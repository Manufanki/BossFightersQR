using System;
using System.Collections.Generic;
using System.Linq;

// The cards a group gets with a higher rank: the loot with the new stars and new items. With
// virtual cards every hero may take one loot card of each star into their deck right away. In a
// campaign the chest has its own cards, and every hero may take some of them.
public sealed class VictoryLoot
{
    private readonly Action<PartyMember> _save;
    private readonly Func<IEnumerable<PartyMember>> _getOthers;
    private readonly Action _update;
    // Every card the decks may hold, so a new one takes the place of an earlier one.
    private readonly IReadOnlyCollection<CardData> _all;

    public IReadOnlyList<int> Stars { get; }
    public IReadOnlyList<CardData> Cards { get; }
    public IReadOnlyList<CardData> Items { get; }

    // The heroes who may choose here. Empty if they play with printed cards.
    public IReadOnlyList<PartyMember> Members { get; }

    // Also the heroes who choose on another device. There is only one copy of every card.
    public IEnumerable<PartyMember> Party => _getOthers != null ? Members.Concat(_getOthers()) : Members;

    public bool IsEmpty => Cards.Count == 0 && Items.Count == 0;
    public bool CanChoose => Members.Count > 0 && Cards.Count > 0;

    // Zero: one card of every star.
    public int CardsPerHero { get; }
    public int MostPerHero => CardsPerHero > 0 ? CardsPerHero : Stars.Count;

    public VictoryLoot(IReadOnlyCollection<CardData> cards, int oldRank, int newRank, IReadOnlyList<PartyMember> members, Action<PartyMember> save,
        Func<IEnumerable<PartyMember>> getOthers = null, Action update = null)
    {
        _update = update;
        _getOthers = getOthers;
        _save = save;
        Members = members ?? Array.Empty<PartyMember>();
        _all = Cards = Enumerable.Range(oldRank + 1, Math.Max(0, newRank - oldRank)).SelectMany(stars => HeroDeck.GetLoot(cards, stars)).ToList();
        Stars = Cards.Select(card => card.lootStars).Distinct().ToList();
        Items = cards.Where(card => card != null && card.isItem && card.fromRank > oldRank && card.fromRank <= newRank)
            .OrderBy(card => card.fromRank).ThenBy(card => card.cardName, StringComparer.Ordinal).ToList();
    }

    public VictoryLoot(IReadOnlyList<CardData> chest, IReadOnlyCollection<CardData> all, IReadOnlyList<CardData> items, int cardsPerHero, IReadOnlyList<PartyMember> members, Action<PartyMember> save)
    {
        _all = all;
        _save = save;
        CardsPerHero = Math.Min(cardsPerHero, Math.Max(1, chest.Count));
        Members = members ?? Array.Empty<PartyMember>();
        Cards = chest.OrderBy(card => card.lootStars).ToList();
        Stars = Cards.Select(card => card.lootStars).Distinct().ToList();
        Items = items;
    }

    // Takes over what other devices changed.
    public void Update() => _update?.Invoke();

    public int CountChosen(PartyMember member) => Cards.Count(card => HeroDeck.Contains(member, card));

    // Takes the card or puts it back. Returns false if another hero has it.
    public bool Choose(PartyMember member, CardData card)
    {
        if (!Cards.Contains(card) || !HeroDeck.Toggle(member, card, _all, Party))
            return false;

        // The first choice makes room for the new one.
        while (CardsPerHero > 0 && CountChosen(member) > CardsPerHero)
            member.loot.Remove(Cards.First(other => other != card && HeroDeck.Contains(member, other)).name);

        _save?.Invoke(member);
        return true;
    }
}
