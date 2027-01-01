using System.Collections.Generic;
using System.Linq;

// Everything that has to be right before somebody plays the card.
public static class CardCheck
{
    public static List<string> Run(CardData card)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(card.cardName))
            problems.Add(Texts.Get("Die Karte braucht einen Namen."));
        if (card.effects.Count == 0)
            problems.Add(Texts.Get("Die Karte braucht mindestens eine Wirkung."));
        if (card.effects.Any(effect => effect is SpecialCardEffect special && string.IsNullOrWhiteSpace(special.description)))
            problems.Add(Texts.Get("Eine Anweisung hat noch keinen Text."));
        if (card.effects.Any(effect => effect is NextCardCardEffect next && !next.repeats && !next.healsByAttack && next.bonus <= 0 && next.lightning <= 0))
            problems.Add(Texts.Get("Die nächste Karte wird noch nicht verändert."));
        if (card.effects.LastOrDefault() is ConditionCardEffect)
            problems.Add(Texts.Get("Unter der Bedingung fehlt eine Wirkung."));
        return problems;
    }
}
