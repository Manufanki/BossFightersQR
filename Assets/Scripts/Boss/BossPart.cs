using System;

// A part of the boss during a fight.
public sealed class BossPart
{
    public BossPartData Data { get; }
    public string Name => Data.name;
    public int MaxHealth { get; }
    public int Health { get; private set; }
    public bool IsDefeated => Health <= 0;

    public BossPart(BossPartData data, int maxHealth)
    {
        Data = data;
        MaxHealth = maxHealth;
        Health = data.startsDefeated ? 0 : maxHealth;
    }

    public bool IsWeakTo(DamageType type, DamageSource source) =>
        (Data.weakness == DamageType.None || Data.weakness == type)
        && (Data.source == BossPartSource.Any || (Data.source == BossPartSource.Attack) == (source == DamageSource.Attack));

    public void SetHealth(int health) => Health = Math.Max(0, Math.Min(MaxHealth, health));
}
