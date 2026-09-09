using System;

// The interaction surface a CardEffectResolver needs from its owner: popup reports,
// target-selection requests, and card completion. Implemented by GameManager.
public interface ICardInteraction
{
    void ShowMessage(string title, string message, Action onDismissed = null);
    void RequestProtectionTarget(ProtectionCardEffect effect, string prompt);
    void RequestExtraTurnTarget(ExtraTurnCardEffect effect, Player preselected, string prompt);
    void RequestCleanseTarget(CleanseAttackCardEffect effect, string prompt);
    void RequestShieldTarget(ShieldStrikeCardEffect effect, string prompt);

    // Called when a player's card queue has fully run out (all popups acknowledged).
    void OnCardFullyResolved(Player player);

    int CurrentRound { get; }
    int BossAttackAgainst(Player player);
}
