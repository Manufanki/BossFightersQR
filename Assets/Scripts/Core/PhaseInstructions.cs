using System;
using UnityEngine;

// Inspector-editable instruction text shown in each phase's popup.
[Serializable]
public class PhaseInstructions
{
    [TextArea] public string planning = "Schilde und Angriffe werden neu verteilt.";
    [TextArea] public string shield = "Seht euch an, wie er sich schützt und wen er angreift.";
    [TextArea] public string action = "Wer beginnt diese Runde?";
    [TextArea] public string attack = "Jetzt treffen seine geplanten Angriffe.";
    [TextArea] public string status = "Alle Marker werden abgehandelt.";
    [TextArea] public string dropCards = "Legt ab, was ihr nicht behalten wollt.";
    [TextArea] public string drawCards = "Füllt eure Hand für die nächste Runde auf.";
}
