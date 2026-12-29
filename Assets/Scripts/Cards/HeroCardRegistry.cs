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

    // Basic cards and upgrades never share a code.
    public bool IsUpgrade(string qrId) => _cards.Exists(card => card.qrId == qrId && card.stars > 0);

    // The basic card first, then its upgrades by stars.
    public IReadOnlyList<HeroCardData> GetCards(HeroType hero) =>
        _cards.Where(card => card.heroType == hero && card.classType == ClassType.All).ToList();

    public IReadOnlyList<HeroCardData> GetCards(ClassType heroClass) =>
        _cards.Where(card => card.classType == heroClass && card.heroType == HeroType.All).ToList();
}
