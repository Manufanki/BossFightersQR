using System;
using UnityEngine;

// Inspector-editable instruction text shown in each phase's popup.
[Serializable]
public class PhaseInstructions
{
    [TextArea, TextSource] public string planning = "Schilde und Angriffe werden neu verteilt.";
    [TextArea, TextSource] public string shield = "Seht euch an, wie er sich schützt und wen er angreift.";
    [TextArea, TextSource] public string action = "Wer beginnt diese Runde?";
    [TextArea, TextSource] public string attack = "Jetzt treffen seine geplanten Angriffe.";
    [TextArea, TextSource] public string status = "Alle Marker werden abgehandelt.";
    [TextArea, TextSource] public string dropCards = "Legt ab, was ihr nicht behalten wollt.";
    [TextArea, TextSource] public string drawCards = "Füllt eure Hand für die nächste Runde auf.";
}
