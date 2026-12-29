using System;

// Starting shield values per damage type, refilled each Shield phase.
[Serializable]
public struct BossShieldSet
{
    public int melee;
    public int ranged;
    public int magic;

    public int this[ShieldType type]
    {
        get
        {
            switch (type)
            {
                case ShieldType.Melee: return melee;
                case ShieldType.Ranged: return ranged;
                case ShieldType.Magic: return magic;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }
}
