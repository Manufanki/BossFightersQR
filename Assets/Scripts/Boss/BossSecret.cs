using System;

// What the boss hides from the players.
[Flags]
public enum BossSecret
{
    None = 0,
    AttackEffects = 1,
    Health = 2
}
