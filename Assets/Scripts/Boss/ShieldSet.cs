using System;

// Current values of all boss shields during a fight.
public sealed class ShieldSet
{
    public static readonly ShieldType[] AllTypes = (ShieldType[])Enum.GetValues(typeof(ShieldType));

    private readonly int[] _values = new int[AllTypes.Length];

    public event Action<ShieldType, int> OnChanged;

    public int this[ShieldType type]
    {
        get => _values[(int)type];
        private set
        {
            _values[(int)type] = value;
            OnChanged?.Invoke(type, value);
        }
    }

    public void Refill(BossShieldSet startingValues)
    {
        foreach (ShieldType type in AllTypes)
            this[type] = startingValues[type];
    }

    public void Increase(ShieldType type, int amount)
    {
        if (amount > 0)
            this[type] += amount;
    }

    public void Set(ShieldType type, int value) => this[type] = Math.Max(0, value);

    // Returns the damage the shield could not absorb; destroyed is true if this hit broke it.
    public int Absorb(ShieldType type, int damage, out bool destroyed)
    {
        int before = this[type];
        int absorbed = Math.Min(before, damage);
        this[type] = before - absorbed;
        destroyed = before > 0 && absorbed == before;
        return damage - absorbed;
    }
}
