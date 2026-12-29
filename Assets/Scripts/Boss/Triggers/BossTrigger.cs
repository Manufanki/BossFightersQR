using System;
using System.Collections.Generic;
using UnityEngine;

// How often a trigger may fire while its condition keeps matching.
public enum TriggerRepeat { Always, OncePerFight, OncePerShieldRefill }

// Base class for modular boss triggers. Each subclass defines its own condition (Matches) and
// repeat rule. The effect list runs when it fires.
[Serializable]
public abstract class BossTrigger
{
    public string triggerName = "New Trigger";

    [TextArea] public string popupText;

    [SerializeReference] public List<BossEffect> effects = new List<BossEffect>();

    public abstract TriggerRepeat Repeat { get; }

    // Recurring abilities (hourglass) can be prevented by cards.
    public virtual bool IsRecurring => false;

    // True if the event fulfils this trigger's condition. Repeats are handled by the caller.
    public abstract bool Matches(BattleEvent battleEvent, BattleState state);
}
