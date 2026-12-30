using System;
using UnityEngine;

// Something the players do at the table that the app cannot do for them.
[Serializable]
public class BossInstructionEffect : BossEffect
{
    [TextArea] public string text;

    public override PreparedBossEffect Prepare(IBossEffectContext context) => new PreparedBossEffect(text, true);
}
