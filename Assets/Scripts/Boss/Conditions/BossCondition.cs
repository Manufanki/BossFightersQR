using System;

// Something that must be true for a trigger to fire. To add a condition, create a
// [Serializable] subclass and implement IsMet; it appears in the Inspector by itself.
[Serializable]
public abstract class BossCondition
{
    public abstract bool IsMet(IBossState state);

    // Reports names that do not exist on the boss.
    public virtual void Check(BossNames names) { }
}
