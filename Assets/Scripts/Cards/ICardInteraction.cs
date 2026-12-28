using System;

// The interaction surface a CardEffectResolver needs from its owner: popup reports,
// target-selection requests, and card completion. Implemented by GameManager.
public interface ICardInteraction
{
    void ShowMessage(CardResolution card, string title, string message, Action onDismissed = null);
    void RequestProtectionTarget(CardResolution card, int amount, string prompt);
    void RequestExtraTurnTarget(CardResolution card, Player preselected, string prompt);
    void RequestCleanseTarget(CardResolution card, string prompt);
    void RequestShieldTarget(CardResolution card, ShieldStrikeCardEffect effect, int amount, string prompt);

    // Keeps the turn on the acting player for the given number of additional actions.
    void GrantExtraActions(Player player, int count);

    // Called when a card's effects have fully run out (all popups acknowledged).
    void OnCardFullyResolved(CardResolution card);

    int CurrentRound { get; }
    int BossAttackAgainst(Player player);
}
