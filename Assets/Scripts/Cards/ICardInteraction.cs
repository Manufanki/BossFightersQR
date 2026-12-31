using System;
using System.Collections.Generic;

// The generic interactions a resolving card needs from the running fight. Knows nothing
// about specific effects. Implemented by GameSession.
public interface ICardInteraction
{
    void ShowMessage(string title, string message, Action onDismissed = null, bool isOptional = false);
    void ShowChoice(string title, string message, IReadOnlyList<ChoiceOption> options);
    void SelectPlayer(string prompt, Action<Player> onSelected, Func<Player, bool> canSelect = null);
    void SelectShield(string prompt, Action<ShieldType> onSelected);

    void GrantExtraActions(Player player, int count);
    void BeginExtraTurn(Player target, Action onFinished, CardPlay play);

    // True for the first wound the boss takes in the running turn.
    bool TryClaimFirstWound();

    void PreventNextRecurringAbility();

    int CurrentRound { get; }
}
