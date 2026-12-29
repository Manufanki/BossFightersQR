// A change an earlier card makes to one played card.
public sealed class NextCardModifier
{
    private bool _isBonusTaken;

    // The name of the card that caused it.
    public string Source { get; }
    public NextCardCardEffect Effect { get; }

    public NextCardModifier(string source, NextCardCardEffect effect)
    {
        Source = source;
        Effect = effect;
    }

    public bool Fits(CardData card) => card.Contains(Effect.kind, Effect.damageType);

    // Only the first matching effect of the card is raised.
    public int TakeBonus(CardKind kind, DamageType type)
    {
        if (_isBonusTaken || kind != Effect.kind || (Effect.damageType != DamageType.None && Effect.damageType != type))
            return 0;

        _isBonusTaken = true;
        return Effect.bonus;
    }
}
