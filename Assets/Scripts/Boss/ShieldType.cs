// The boss shields. Values match the first DamageType entries, because existing boss assets
// store them as numbers.
public enum ShieldType
{
    Melee = DamageType.Melee,
    Ranged = DamageType.Ranged,
    Magic = DamageType.Magic
}

public static class ShieldTypeExtensions
{
    // Only these are attacks in the words of the cards; True and Poison are losses of life and tokens.
    public static bool IsAttack(this DamageType damageType) => damageType.TryGetShield(out _);

    // True and Poison damage have no matching shield.
    public static bool TryGetShield(this DamageType damageType, out ShieldType shield)
    {
        shield = (ShieldType)damageType;
        return damageType == DamageType.Melee || damageType == DamageType.Ranged || damageType == DamageType.Magic;
    }
}
