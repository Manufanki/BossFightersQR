using System;
using UnityEngine;

// How a boss attack picks its targets each round.
public enum BossAttackTarget
{
    AllPlayers,
    SingleRandomPlayer,
    EachPlayer
}

// Whether one attack is drawn for the whole group, one for every hero, or none until an ability
// threatens a hero (BossThreatenEffect).
public enum BossAttackSelection
{
    OneForAll,
    OnePerHero,
    OnlyByAbilities
}

// One boss attack the boss can plan in Phase 1 and execute in Phase 4.
[Serializable]
public class BossAttack
{
    public string name;
    [Tooltip("Not used if the boss draws one attack per hero.")]
    public BossAttackTarget target = BossAttackTarget.AllPlayers;
    public int minDamage;
    [Tooltip("0 without a status effect: the hero is spared.")]
    public int maxDamage;
    public StatusEffectType statusEffect;
    [Min(1)] public int statusTokens = 1;
    [Tooltip("How often this attack is drawn compared to the others.")]
    [Min(1)] public int weight = 1;
    [Min(1)] public int fromRound = 1;
    public Difficulty minDifficulty = Difficulty.Beginner;
    [TextArea] public string description;

    public bool IsHarmless => maxDamage <= 0 && statusEffect == StatusEffectType.None;
    public bool IsAvailable(int round, Difficulty difficulty) => round >= fromRound && difficulty >= minDifficulty;
}
