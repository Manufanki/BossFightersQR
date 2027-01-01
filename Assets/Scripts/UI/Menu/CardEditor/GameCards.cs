using System;
using System.Collections.Generic;
using System.Linq;

// The cards of the game to choose from: first the group, then the card.
public static class GameCards
{
    public static List<(string Name, List<CardData> Cards)> GetGroups(IEnumerable<CardData> cards)
    {
        List<CardData> usable = cards.Where(IsUsable).OrderBy(card => card.Title, StringComparer.Ordinal).ToList();
        IEnumerable<(string, List<CardData>)> loot = Enumerable.Range(1, HeroGroup.MaxRank).Select(stars => (Texts.Format($"Beute mit {GetStars(stars)}"), usable.Where(card => card.lootStars == stars).ToList()));
        var items = new[] { (Texts.Get("Gegenstände"), usable.Where(card => card.isItem).ToList()) };
        IEnumerable<(string, List<CardData>)> heroes = usable.Where(card => !card.isItem && card.lootStars == 0 && GetOwner(card).Length > 0)
            .GroupBy(GetOwner).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => (group.Key, group.ToList()));
        return loot.Concat(items).Concat(heroes).Where(group => group.Item2.Count > 0).ToList();
    }

    // Slime belongs to the bosses.
    private static bool IsUsable(CardData card) => card != null && !VirtualTable.HasRule(card, SpecialRule.RecoverLostCards);

    private static string GetOwner(CardData card) => GameText.GetName(card.heroType, card.classType);

    public static string GetStars(int stars) => stars == 1 ? Texts.Get("1 Stern") : Texts.Format($"{stars} Sternen");

    // Own cards come first.
    public static void Pick(EditorSheet sheet, IEnumerable<CardData> cards, IReadOnlyList<CardData> own, Action<CardData> onChosen)
    {
        List<(string Name, List<CardData> Cards)> groups = GetGroups(cards);
        if (own.Count > 0)
            groups.Insert(0, (Texts.Get("Meine Karten"), own.ToList()));
        sheet.Pick(Texts.Get("Aus welcher Gruppe?"), groups.Select(group => new EditorChoice
        {
            Text = group.Name,
            Detail = group.Cards.Count == 1 ? Texts.Get("1 Karte") : Texts.Format($"{group.Cards.Count} Karten"),
            Keywords = string.Join("\n", group.Cards.Select(card => card.Title)),
            OnChosen = () => sheet.Pick(Texts.Get("Welche Karte?"), group.Cards.Select(card => new EditorChoice
            {
                Text = card.Title, Detail = card.Text?.Replace("\n", " "), Picture = card.picture, OnChosen = () => onChosen(card)
            }).ToList())
        }).ToList());
    }
}
