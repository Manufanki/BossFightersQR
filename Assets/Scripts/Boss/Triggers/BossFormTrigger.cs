using System;
using UnityEngine;

// Fires when the boss changes into the form.
[Serializable]
public class BossFormTrigger : BossTrigger
{
    [Tooltip("Empty: the boss leaves all forms.")]
    public string form;

    public override TriggerRepeat Repeat => TriggerRepeat.Always;

    public override bool Matches(BattleEvent battleEvent, BattleState state) =>
        battleEvent is FormEnteredEvent entered && entered.Form == (form ?? string.Empty);

    public override void Check(BossNames names) => names.CheckForm(form);
}
