using System;

// Deals instant damage to hero health: all players, the currently active player, or a random player.
[Serializable]
public class BossDamagePlayersEffect : BossEffect
{
    public BossTargetMode targetMode = BossTargetMode.AllPlayers;
    public BossEffectValue damage;
}
