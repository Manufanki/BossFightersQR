using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum BossShieldChoice { All, Melee, Ranged, Magic, Random, Lowest, Highest, Broken }
public enum BossShieldChange { Raise, Lower, SetTo }

// Changes one or more shields and may put a mark on them. No shield breaks through this.
[Serializable]
public class BossShieldChangeEffect : BossEffect
{
    public BossShieldChoice shields;
    public BossShieldChange change;
    public BossEffectValue amount;
    [Tooltip("The changed shields carry this mark from now on. None: marks stay as they are.")]
    public ShieldMark mark;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int value = context.Evaluate(amount);
        ShieldType[] types = Choose(context).ToArray();
        string names = types.Length == ShieldSet.AllTypes.Length ? Texts.Get("Alle Schilde") : string.Join(", ", types.Select(GameText.GetShieldName));
        string text = types.Length == 0 ? Texts.Get("Kein Schild verändert sich.") : $"{names}: {Describe(value)}.";
        return new PreparedBossEffect(text, amount.IsVariable || shields > BossShieldChoice.Magic, () =>
        {
            foreach (ShieldType type in types)
            {
                int now = context.Boss.GetShield(type);
                context.Boss.SetShield(type, change == BossShieldChange.SetTo ? value : change == BossShieldChange.Raise ? now + value : now - value);
                if (mark != ShieldMark.None)
                    context.Boss.SetShieldMark(type, mark);
            }
        });
    }

    private string Describe(int value) =>
        change == BossShieldChange.SetTo ? Texts.Format($"steigen auf {value}") : change == BossShieldChange.Raise ? $"+{value}" : $"-{value}";

    private IEnumerable<ShieldType> Choose(IBossEffectContext context)
    {
        IReadOnlyList<ShieldType> all = ShieldSet.AllTypes;
        switch (shields)
        {
            case BossShieldChoice.Melee: return new[] { ShieldType.Melee };
            case BossShieldChoice.Ranged: return new[] { ShieldType.Ranged };
            case BossShieldChoice.Magic: return new[] { ShieldType.Magic };
            case BossShieldChoice.Random: return new[] { all[context.Random.Range(0, all.Count)] };
            case BossShieldChoice.Lowest: return all.OrderBy(context.Boss.GetShield).Take(1);
            case BossShieldChoice.Highest: return all.OrderByDescending(context.Boss.GetShield).Take(1);
            case BossShieldChoice.Broken: return all.Where(type => context.Boss.GetShield(type) == 0);
            default: return all;
        }
    }

    public override void Check(BossNames names) => amount.Check(names);
}
