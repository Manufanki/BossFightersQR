// Where a card is played from and what is different about it. The default is a normal hand card.
public readonly struct CardPlay
{
    // Cards from a pile are no hand cards: panic and curses do not care about them.
    public readonly bool IsFromPile;
    public readonly bool IgnoresLightning;

    // Only checked with virtual cards: a hand card with an attack or the waterskin (dwarf).
    public readonly bool MustAttack;

    // Instead of playing the card, the pile may be sorted with Opas Glasauge (troll).
    public readonly bool CanSortPile;

    public static CardPlay FromPile(bool ignoresLightning = false, bool canSortPile = false) =>
        new CardPlay(true, ignoresLightning, false, canSortPile);
    public static CardPlay WithAttack() => new CardPlay(false, false, true, false);

    private CardPlay(bool isFromPile, bool ignoresLightning, bool mustAttack, bool canSortPile)
    {
        IsFromPile = isFromPile;
        IgnoresLightning = ignoresLightning;
        MustAttack = mustAttack;
        CanSortPile = canSortPile;
    }
}
