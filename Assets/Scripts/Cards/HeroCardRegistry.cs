using System.Collections.Generic;
using System.Linq;

// Finds hero and class cards by QR code or by hero and class.
public class HeroCardRegistry
{
    private readonly List<HeroCardData> _cards;

    public HeroCardRegistry(IEnumerable<HeroCardData> cards)
    {
        _cards = cards.Where(card => card != null).OrderBy(card => card.stars).ToList();
    }

    // Upgrades that share the code belong to the same hero or class.
    public bool TryGet(string qrId, out HeroType hero, out ClassType heroClass)
    {
        HeroCardData card = _cards.Find(candidate => candidate.qrId == qrId);
        hero = card != null ? card.heroType : HeroType.All;
        heroClass = card != null ? card.classType : ClassType.All;
        return card != null;
    }

    // Upgrades that share a code are unlocked one after the other; this is the first of them.
    public HeroCardData FindFirst(string qrId) => _cards.Find(card => card.qrId == qrId);

    // The best card a group of this rank has, or null if the hero has no cards.
    public HeroCardData GetCard(HeroType hero, int rank) => GetCards(hero).LastOrDefault(card => card.stars <= rank);
    public HeroCardData GetCard(ClassType heroClass, int rank) => GetCards(heroClass).LastOrDefault(card => card.stars <= rank);

    // The basic card first, then its upgrades by stars.
    public IReadOnlyList<HeroCardData> GetCards(HeroType hero) =>
        _cards.Where(card => card.heroType == hero && card.classType == ClassType.All).ToList();

    public IReadOnlyList<HeroCardData> GetCards(ClassType heroClass) =>
        _cards.Where(card => card.classType == heroClass && card.heroType == HeroType.All).ToList();
}
