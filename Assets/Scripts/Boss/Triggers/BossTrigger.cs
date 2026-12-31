using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// How often a trigger may fire while its condition keeps matching.
public enum TriggerRepeat { Always, OncePerFight, OncePerShieldRefill }

// An additional limit set per ability.
public enum TriggerLimit { None, OncePerRound, OncePerHeroAndRound, OncePerFight }

// Base class for modular boss triggers: one ability of the boss. Each subclass defines the event
// it waits for (Matches) and its repeat rule. The effect list runs when it fires. To add a
// trigger, create a [Serializable] subclass; it appears in the Inspector by itself.
[Serializable]
public abstract class BossTrigger
{
    public string triggerName = "New Trigger";

    [TextArea] public string popupText;

    [Tooltip("Shows what happens below the popup text. Off, only rolled results are added to it.")]
    public bool showEffects;

    [Tooltip("The effects happen without a popup.")]
    public bool silent;

    public TriggerLimit limit;

    [Tooltip("All of them must be met.")]
    [SerializeReference] public List<BossCondition> conditions = new List<BossCondition>();

    [SerializeReference] public List<BossEffect> effects = new List<BossEffect>();

    public abstract TriggerRepeat Repeat { get; }

    // Recurring abilities (hourglass) can be prevented by cards.
    public virtual bool IsRecurring => false;

    // What the rule card calls this kind of ability.
    public virtual BossSymbol Symbol => BossSymbol.None;

    // True if the event fulfils this trigger's condition. Repeats are handled by the caller.
    public abstract bool Matches(BattleEvent battleEvent, BattleState state);

    // Reports names that do not exist on the boss.
    public virtual void Check(BossNames names) { }

    public bool AreConditionsMet(IBossState state) =>
        conditions == null || conditions.All(condition => condition == null || condition.IsMet(state));
}
