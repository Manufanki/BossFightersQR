using System;

// The generic interactions a resolving card needs from the running fight. Knows nothing
// about specific effects. Implemented by GameSession.
public interface ICardInteraction
{
    void ShowMessage(string title, string message, Action onDismissed = null);
    void SelectPlayer(Action<Player> onSelected, Func<Player, bool> canSelect = null);
    void SelectShield(Action<ShieldType> onSelected);

    void GrantExtraActions(Player player, int count);
    void BeginExtraTurn(Player target, Action onFinished);

    int CurrentRound { get; }
}
