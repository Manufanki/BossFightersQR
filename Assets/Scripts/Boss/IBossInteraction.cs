using System;
using System.Collections.Generic;

// What boss abilities need from the running fight. Implemented by GameSession. All steps run
// before everything that is already waiting.
public interface IBossInteraction
{
    void Tell(string title, string message, Action onDismissed = null);
    void Ask(string title, string question, IReadOnlyList<ChoiceOption> options);
    void ChooseHero(string title, string prompt, Action<Player> onChosen);
    void ExecutePlannedAttacks(bool planNewAttacks);
}
