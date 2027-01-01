using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum BossPartChange { Restore, Heal, Damage, Defeat }

// Brings a part back, or changes its health.
[Serializable]
public class BossPartEffect : BossEffect
{
    [Tooltip("Empty: all parts that stand, or all defeated ones for Restore.")]
    public string part;
    public BossPartChange change;
    [Tooltip("Only used by Heal and Damage.")]
    public BossEffectValue amount;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int value = context.Evaluate(amount);
        BossPart[] parts = Choose(context.Boss).ToArray();
        string names = parts.Length > 0 ? string.Join(", ", parts.Select(found => found.Name)) : Texts.Get("Kein Körperteil");
        return new PreparedBossEffect($"{names}: {Describe(value)}.", amount.IsVariable || string.IsNullOrEmpty(part), () =>
        {
            foreach (BossPart found in parts)
                context.Boss.SetPartHealth(found, GetHealth(found, value));
        });
    }

    private IEnumerable<BossPart> Choose(BossController boss)
    {
        if (string.IsNullOrEmpty(part))
            return change == BossPartChange.Restore ? boss.Parts.Where(found => found.IsDefeated) : boss.PresentParts;

        return boss.Parts.Where(found => found.Name == part);
    }

    private int GetHealth(BossPart found, int value)
    {
        switch (change)
        {
            case BossPartChange.Heal: return found.Health + value;
            case BossPartChange.Damage: return found.Health - value;
            case BossPartChange.Defeat: return 0;
            default: return found.MaxHealth;
        }
    }

    private string Describe(int value)
    {
        switch (change)
        {
            case BossPartChange.Heal: return Texts.Format($"+{value} Leben");
            case BossPartChange.Damage: return Texts.Format($"-{value} Leben");
            case BossPartChange.Defeat: return Texts.Get("besiegt");
            default: return Texts.Get("wieder da");
        }
    }

    public override void Check(BossNames names)
    {
        amount.Check(names);
        if (!string.IsNullOrEmpty(part))
            names.CheckPart(part);
    }
}
