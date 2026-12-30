using System;
using UnityEngine;

// The boss is in the given form, or in any other one.
[Serializable]
public class BossFormCondition : BossCondition
{
    [Tooltip("Empty: the boss has no form.")]
    public string form;
    public bool isNot;

    public override bool IsMet(IBossState state) => (state.Boss.FormName == (form ?? string.Empty)) != isNot;
    public override void Check(BossNames names) => names.CheckForm(form);
}
