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
    // True and Poison damage have no matching shield.
    public static bool TryGetShield(this DamageType damageType, out ShieldType shield)
    {
        shield = (ShieldType)damageType;
        return damageType == DamageType.Melee || damageType == DamageType.Ranged || damageType == DamageType.Magic;
    }
}
