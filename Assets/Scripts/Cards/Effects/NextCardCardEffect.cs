using System;
using UnityEngine;

// Changes the next card that is played, if it contains the given kind of effect.
[Serializable]
public class NextCardCardEffect : CardEffect
{
    public CardKind kind = CardKind.Attack;
    [Tooltip("None = any type.")]
    public DamageType damageType = DamageType.None;
    [Tooltip("Added to the first matching effect.")]
    public int bonus;
    public int lightning;
    public bool repeats;
    [Tooltip("A hero regains as much health as the attack was strong.")]
    public bool healsByAttack;

    public override void Resolve(IEffectContext context)
    {
        string type = damageType == DamageType.None ? string.Empty : $"{GameText.GetPrefix(damageType)}-";
        string condition = kind == CardKind.Protection ? "einen Schutz" : $"einen {type}Angriff";
        context.Announce($"Hat die nächste gespielte Karte {condition}, {DescribeChange()}.", () => context.ModifyNextCard(this));
    }

    private string DescribeChange()
    {
        if (repeats)
            return "wird sie wiederholt";
        if (healsByAttack)
            return "heilt sie einen Helden um dessen Stärke";
        return bonus > 0 ? $"wird er um {bonus} erhöht" : $"bringt sie {GameText.GetActions(lightning)} mehr";
    }
}
