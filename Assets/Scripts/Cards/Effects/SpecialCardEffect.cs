using System;
using UnityEngine;

// Star-symbol effect: free-text special rule described on the card.
[Serializable]
public class SpecialCardEffect : CardEffect
{
    [TextArea] public string description;

    public override void Resolve(IEffectContext context)
    {
        context.Heroes.CardTable?.PrepareSpecial(description);
        context.Report(string.IsNullOrWhiteSpace(description) ? "Führt den Spezialeffekt der Karte aus." : description);
    }
}
