using System;
using System.Collections.Generic;
using UnityEngine;

// A state of the boss with its own rules, e.g. flying or on the ground. The boss changes it
// with a BossEnterFormEffect. Without a form, the values on BossData count.
[Serializable]
public class BossFormData
{
    public string name;
    [Tooltip("New starting health, scaled like the health of the boss. 0 keeps the health.")]
    [Min(0)] public int maxHP;
    public BossShieldSet shields;
    public BossShieldRules shieldRules = new BossShieldRules();
    [Tooltip("The attacks in this form. Empty: the attacks of the boss.")]
    public List<BossAttack> attacks = new List<BossAttack>();
    [Tooltip("Added to every planned attack. May be negative.")]
    public int attackBonus;
    [Tooltip("Attacks of these types do nothing.")]
    public List<DamageType> immuneTo = new List<DamageType>();

    [Tooltip("Shown during the fight while the boss is in this state. Empty: the picture of the boss.")]
    public Texture2D fightPicture;
    [Tooltip("The same for wide screens.")]
    public Texture2D banner;
}
