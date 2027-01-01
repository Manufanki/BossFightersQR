using System;
using UnityEngine;

// The boss immediately loses health for each of its poison tokens.
[Serializable]
public class PoisonBurstCardEffect : CardEffect
{
    [Tooltip("How often every token deals its damage.")]
    public int times = 1;
    public bool removesTokens;

    public override void Resolve(IEffectContext context)
    {
        int damage = context.Boss.PoisonDamage * times;
        string text = Texts.Format($"Der Boss verliert {damage} Leben durch Gift.");
        context.Announce(removesTokens ? text + Texts.Get(" Danach verliert er alle Giftmarker.") : text, () =>
        {
            context.Boss.LoseHP(damage);
            if (removesTokens)
                context.Boss.ClearPoison();
        });
    }
}
