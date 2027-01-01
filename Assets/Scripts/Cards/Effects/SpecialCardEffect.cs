using System;
using UnityEngine;

// What a special effect does with the cards of its hero, if the app moves them.
public enum SpecialRule
{
    // Only the text says what to do.
    None,
    // The next card from the pile is one of the top three.
    PlayBestOfThree,
    // The next card from the pile may come from the discard pile, and leaves the fight.
    PlayFromDiscardPile,
    SortTopThree,
    RecoverLostCards
}

// Star-symbol effect: free-text special rule described on the card.
[Serializable]
public class SpecialCardEffect : CardEffect
{
    [TextArea] public string description;
    public SpecialRule rule;

    public override void Resolve(IEffectContext context)
    {
        ICardTable table = context.Heroes.CardTable;
        string message = string.IsNullOrWhiteSpace(description) ? Texts.Get("Führt den Spezialeffekt der Karte aus.") : Texts.Get(description);
        // Virtual cards show what happens.
        if (table is { LetsPlayersChoose: true } && table.MovesCardsOf(context.Player))
            context.Announce(message, () => table.PrepareSpecial(context.Player, rule));
        else
        {
            table?.PrepareSpecial(context.Player, rule);
            context.Report(message);
        }
    }
}
