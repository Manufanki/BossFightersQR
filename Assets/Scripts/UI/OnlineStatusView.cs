using UnityEngine.UIElements;

// Only in an online fight: problems with the connection, and the way to the lobby, where somebody
// else can take over the hero of a player who had to leave.
public sealed class OnlineStatusView : UiView
{
    private readonly OnlineFight _fight;
    private readonly Label _status;

    // Without an online fight nothing is shown.
    public OnlineStatusView(VisualElement root, OnlineFight fight, GameSession session)
    {
        _fight = fight;
        _status = root.Q<Label>("online-status");
        Button lobbyButton = root.Q<Button>("open-lobby-button");
        SetVisible(lobbyButton, fight != null);
        SetVisible(_status, false);
        if (fight == null)
            return;

        BindClick(lobbyButton, GameScenes.OpenMenu);
        Bind(() => fight.OnChanged += Refresh, () => fight.OnChanged -= Refresh);
        Refresh();
    }

    private void Refresh()
    {
        string text = !_fight.HasConnection ? Texts.Get("Keine Verbindung. Es geht weiter, sobald du wieder online bist.")
            : _fight.IsOutOfStep ? Texts.Get("Eure Geräte zeigen nicht denselben Kampf. Ladet alle die Seite neu.")
            : string.Empty;
        _status.text = text;
        SetVisible(_status, text.Length > 0);
    }
}
