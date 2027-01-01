using System;
using UnityEngine;

// Changes the form of the boss: its shields are rebuilt and other attacks and rules count.
[Serializable]
public class BossEnterFormEffect : BossEffect
{
    [Tooltip("Empty: the boss leaves its form.")]
    public string form;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int health = context.Boss.Data.FindForm(form)?.maxHP ?? 0;
        string text = string.IsNullOrEmpty(form) ? Texts.Get("Der Boss kehrt in seine normale Form zurück.") : Texts.Format($"Der Boss ist jetzt: {form}.");
        return new PreparedBossEffect(health > 0 ? Texts.Format($"{text} Er hat neue Leben.") : text, false, () => context.Boss.EnterForm(form));
    }

    public override void Check(BossNames names) => names.CheckForm(form);
}
