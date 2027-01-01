using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One part in a BossPartsWidget.
[Serializable]
public class BossPartEntry
{
    public string part;
    [Tooltip("Shown above the bar. Empty: the name of the part.")]
    public string label;
    [Tooltip("What the players have to expect of it while it is active.")]
    public string hint;
    [Tooltip("Shown instead when it is defeated while it is active.")]
    public string defeatedHint;
}

// Several parts side by side with a bar each, e.g. the heads of an ogre. The ones that count
// right now stand out.
[Serializable]
public class BossPartsWidget : BossWidget
{
    private static readonly BossWidgetSlot[] Places = { BossWidgetSlot.BelowName };

    public List<BossPartEntry> parts = new List<BossPartEntry>();

    public override string Kind => "parts";
    public override IReadOnlyList<BossWidgetSlot> Slots => Places;

    public override bool ShowsPart(string part) => parts.Any(entry => entry.part == part);

    public static string GetLabel(BossPartEntry entry) => string.IsNullOrEmpty(entry.label) ? entry.part : entry.label;

    // Whether the part has its turn, defeated or not. Among guards it is the one that defends.
    public static bool IsActive(BossController boss, BossPart part)
    {
        if (!string.IsNullOrEmpty(part.Data.form) && part.Data.form != boss.FormName)
            return false;
        return part.Data.rule != BossPartRule.Guards || part == boss.Guard;
    }

    public override void Check(BossNames names)
    {
        base.Check(names);
        if (parts.Count == 0)
            names.Report(names.Owner, Texts.Get("Die Anzeige hat keine Körperteile."));
        foreach (BossPartEntry entry in parts)
            names.CheckPart(entry.part);
    }
}
