using System.Collections.Generic;
using UnityEngine;

// A boss definition: base stats, attacks, the modular trigger list, and what the menu shows.
[CreateAssetMenu(fileName = "NewBoss", menuName = "BossFightersQR/Boss Data")]
public class BossData : ScriptableObject
{
    public string bossName;
    [Tooltip("Health at the difficulty Advanced. The other difficulties are a percentage of it.")]
    public int maxHP = 50;
    public DifficultyHealth difficultyHealth = new DifficultyHealth();
    public BossShieldSet initialShields;

    [Header("Menu")]
    [Tooltip("The number in the star of the boss information.")]
    [Min(0)] public int rank;
    [Tooltip("Round in which the boss becomes enraged; 0 = never. Only shown in the menu so far, the fight does not react to it.")]
    [Min(0)] public int enrageRound;
    [Tooltip("Wide picture for the boss list and the fight on wide screens.")]
    public Texture2D banner;
    [Tooltip("Upright picture behind the boss information.")]
    public Texture2D backdrop;
    [Tooltip("Upright picture of the boss, shown during the fight. Without it, the backdrop is used.")]
    public Texture2D fightPicture;
    [TextArea(3, 10)] public string legend;
    [TextArea(3, 10)] public string tips;
    [TextArea(3, 10)] public string abilities;

    [Header("Fight")]
    public List<BossAttack> attacks = new List<BossAttack>();

    [Header("Modular Abilities")]
    [SerializeReference] public List<BossTrigger> modularTriggers = new List<BossTrigger>();

    public int GetMaxHP(Difficulty difficulty) => difficultyHealth.Apply(maxHP, difficulty);

    // Every status effect the heroes may receive, i.e. the tokens the players need to have ready.
    public IReadOnlyCollection<StatusEffectType> GetStatusEffects()
    {
        var types = new SortedSet<StatusEffectType>();
        foreach (BossAttack attack in attacks)
            types.Add(attack.statusEffect);
        foreach (BossTrigger trigger in modularTriggers)
            foreach (BossEffect effect in trigger?.effects ?? new List<BossEffect>())
                if (effect is BossStatusPlayersEffect status)
                    types.Add(status.statusEffect);
        types.Remove(StatusEffectType.None);
        return types;
    }
}
