// Where a card is played from and what is different about it. The default is a normal hand card.
public readonly struct CardPlay
{
    // Cards from a pile are no hand cards: panic and curses do not care about them.
    public readonly bool IsFromPile;
    public readonly bool IgnoresLightning;

    public static CardPlay FromPile(bool ignoresLightning = false) => new CardPlay(true, ignoresLightning);

    private CardPlay(bool isFromPile, bool ignoresLightning)
    {
        IsFromPile = isFromPile;
        IgnoresLightning = ignoresLightning;
    }
}
