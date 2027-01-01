using System;
using System.Collections.Generic;

// What boss abilities need from the running fight. Implemented by GameSession. All steps run
// before everything that is already waiting.
public interface IBossInteraction
{
    void Tell(BossSymbol symbol, string title, string message, Action onDismissed = null);
    void Ask(BossSymbol symbol, string title, string question, IReadOnlyList<ChoiceOption> options, Question about);
    void ChooseHero(BossSymbol symbol, string title, string prompt, Action<Player> onChosen);
    void ExecutePlannedAttacks(bool planNewAttacks);
}
