using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The places for displays on the fight screen. Assets store the numbers, so new ones go to the end.
public enum BossWidgetSlot { BelowName, Corner }

// The pictures and colours to choose from. Assets store the numbers, so new ones go to the end.
public enum BossWidgetSymbol { None, Lightning, Time, Heart, Skull, Claw, Shield, Melee, Ranged, Magic, Poison, Panic, Paralysis, Fire, Slime, Curse }
public enum BossWidgetColor { Red, Orange, Yellow, Green, Blue, Purple, Grey }

// A display of the boss on the fight screen, e.g. a bar. It only reads the state of the fight
// and never changes it: without its displays, a boss plays the same. To add a kind, create a
// [Serializable] subclass and a view for its Kind in BossWidgetViews.
[Serializable]
public abstract class BossWidget
{
    // Stands for this kind in saved bosses outside of Unity, so it must never change.
    public abstract string Kind { get; }

    // Where this kind fits. The first one is the usual place.
    public abstract IReadOnlyList<BossWidgetSlot> Slots { get; }

    public string title;
    public BossWidgetSlot slot;
    public BossWidgetSymbol symbol;
    public BossWidgetColor color;

    [Tooltip("A short text below. {zahl} or {number} stands for the number below.")]
    public string hint;
    public BossEffectValue hintValue;

    [Tooltip("Only shown while all of them are met.")]
    [SerializeReference] public List<BossCondition> conditions = new List<BossCondition>();

    public bool IsVisible(IBossState state) => conditions.All(condition => condition == null || condition.IsMet(state));

    public string GetHint(IBossState state) =>
        string.IsNullOrEmpty(hint) ? string.Empty : hint.Replace("{zahl}", "{number}").Replace("{number}", GameText.GetNumber(hintValue.Calculate(state)));

    // What the players can already read here, so it is not listed a second time.
    public virtual bool ShowsVariable(string variable) => false;
    public virtual bool ShowsPart(string part) => false;

    public virtual void Check(BossNames names)
    {
        if (!Slots.Contains(slot))
            names.Report(names.Owner, Texts.Format($"Die Anzeige passt nicht an den Platz „{BossWords.GetName(slot)}“."));
        CheckValue(names, hintValue);
        foreach (BossCondition condition in conditions)
        {
            if (condition == null)
                names.Report(names.Owner, Texts.Get("Eine Bedingung der Anzeige fehlt."));
            else if (condition.IsRandom)
                names.Report(names.Owner, Texts.Get("Eine Anzeige kann nicht vom Zufall abhängen."));
            condition?.Check(names);
        }
    }

    protected static void CheckValue(BossNames names, BossEffectValue value)
    {
        value.Check(names);
        if (value.IsRandom)
            names.Report(names.Owner, Texts.Get("Eine Anzeige kann keine Zufallszahl zeigen."));
    }
}

// A display of one number between 0 and its highest value.
[Serializable]
public abstract class BossValueWidget : BossWidget
{
    public BossEffectValue value = new BossEffectValue { mode = BossEffectValue.Mode.Variable };

    public int GetValue(IBossState state) => Math.Max(0, value.Evaluate(state));

    public override bool ShowsVariable(string variable) => value.mode == BossEffectValue.Mode.Variable && value.name == variable;
    public override bool ShowsPart(string part) => value.mode == BossEffectValue.Mode.PartHealth && value.name == part;

    public override void Check(BossNames names)
    {
        base.Check(names);
        CheckValue(names, value);
    }
}
