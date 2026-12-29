using System;
using UnityEngine;

// What a part does with the damage that would hit the health of the boss.
public enum BossPartRule
{
    // Part and boss both lose the full damage, e.g. the head of an ogre.
    Shares,

    // The part takes the damage for the boss, e.g. a servant in front of it.
    Blocks,

    // Like Blocks, but only one guard at a time defends, against every type of attack.
    Guards
}

// Whether attacks or supports hit the part.
public enum BossPartSource { Any, Attack, Support }

// Something with its own health next to the boss: a head, a tentacle, a servant, a bar that
// makes the boss land. Triggers, conditions and effects refer to it by name.
[Serializable]
public class BossPartData
{
    public string name;
    [Tooltip("Scaled like the health of the boss.")]
    [Min(1)] public int health = 10;
    public BossPartRule rule;
    [Tooltip("Damage of this type hits the part. None: every type.")]
    public DamageType weakness = DamageType.None;
    public BossPartSource source;
    [Tooltip("Only used by guards: what an attack does that is not their weakness.")]
    [Min(0)] public int otherDamage = 1;
    [Tooltip("Only used by Blocks and Guards: what the boss itself loses at most per hit.")]
    [Min(0)] public int damageToBoss;
    [Tooltip("The part only counts in this form of the boss. Empty: always.")]
    public string form;
    [Tooltip("The part is not there until an effect restores it.")]
    public bool startsDefeated;
}
