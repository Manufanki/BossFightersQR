using System;
using System.Collections.Generic;
using System.Linq;

// Cards one hero has to choose from, e.g. what they discard.
public sealed class CardSelection
{
    public Player Player;
    public string Title;
    public string Text;
    public IReadOnlyList<CardData> Cards;
    public int Minimum = 1;
    public int Maximum = 1;

    // True if the order of the taps matters.
    public bool IsOrdered;

    // Called with the chosen positions in Cards: a deck may hold the same card twice (slime).
    public Action<IReadOnlyList<int>> OnChosen;

    public bool Accepts(IReadOnlyCollection<int> chosen) => chosen.Count >= Minimum && chosen.Count <= Maximum
        && chosen.Distinct().Count() == chosen.Count && chosen.All(index => index >= 0 && index < Cards.Count);
}
