using System.Collections.Generic;
using System.Linq;

// The shuffled curse pile of one fight. The discard pile is only shuffled in when it is needed.
public sealed class CurseDeck
{
    private readonly IRandom _random;
    private readonly List<CurseCardData> _drawPile;
    private readonly List<CurseCardData> _discardPile = new List<CurseCardData>();

    // Curses with more stars join after the boss of that rank: one star before boss 2, two
    // stars before boss 3 and so on.
    public static int GetHighestStars(int bossRank) => bossRank > 1 ? bossRank - 1 : 1;

    public CurseDeck(IEnumerable<CurseCardData> curses, int highestStars, IRandom random)
    {
        _random = random;
        _drawPile = curses.Where(curse => curse != null && curse.stars <= highestStars)
            .SelectMany(curse => Enumerable.Repeat(curse, curse.copies)).ToList();
    }

    // Null if every curse is already with a hero.
    public CurseCardData Draw()
    {
        if (_drawPile.Count == 0)
        {
            _drawPile.AddRange(_discardPile);
            _discardPile.Clear();
        }
        if (_drawPile.Count == 0)
            return null;

        int index = _random.Range(0, _drawPile.Count);
        CurseCardData curse = _drawPile[index];
        _drawPile.RemoveAt(index);
        return curse;
    }

    public void Discard(CurseCardData curse) => _discardPile.Add(curse);
}
