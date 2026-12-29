using UnityEngine.UIElements;

// The phase instruction popup and the message popup. Their state lives in GameDialogs, so an
// open popup survives a UI reload.
public sealed class DialogView : HudView
{
    private readonly VisualElement _phasePopup;
    private readonly Label _phaseTitle;
    private readonly Label _phaseMessage;
    private readonly Button _closePhaseButton;
    private readonly VisualElement _messagePopup;
    private readonly Label _messageTitle;
    private readonly Label _messageText;

    public DialogView(VisualElement root, GameSession session) : base(session)
    {
        _phasePopup = root.Q<VisualElement>("phase-popup");
        _phaseTitle = root.Q<Label>("phase-popup-title");
        _phaseMessage = root.Q<Label>("phase-popup-message");
        _closePhaseButton = root.Q<Button>("close-phase-popup-button");
        _messagePopup = root.Q<VisualElement>("message-popup");
        _messageTitle = root.Q<Label>("message-popup-title");
        _messageText = root.Q<Label>("message-popup-text");
        Button closeMessageButton = root.Q<Button>("close-message-popup-button");

        GameDialogs dialogs = session.Dialogs;
        Bind(() => _closePhaseButton.clicked += session.DismissPhasePopup, () => _closePhaseButton.clicked -= session.DismissPhasePopup);
        Bind(() => closeMessageButton.clicked += CloseMessage, () => closeMessageButton.clicked -= CloseMessage);
        Bind(() => dialogs.OnPhasePopupRequested += ShowPhase, () => dialogs.OnPhasePopupRequested -= ShowPhase);
        Bind(() => dialogs.OnPhasePopupDismissed += HidePhase, () => dialogs.OnPhasePopupDismissed -= HidePhase);
        Bind(() => dialogs.OnMessagePopupRequested += ShowMessage, () => dialogs.OnMessagePopupRequested -= ShowMessage);

        if (dialogs.HasActivePhasePopup)
            ShowPhase(dialogs.ActivePopupPhase, dialogs.ActivePopupText);
        else
            HidePhase();

        if (dialogs.HasActiveMessagePopup)
            ShowMessage(dialogs.ActiveMessageTitle, dialogs.ActiveMessageText);
        else
            SetVisible(_messagePopup, false);
    }

    private void ShowPhase(GamePhase phase, string instructionText)
    {
        _phaseTitle.text = phase.ToString();
        _phaseMessage.text = instructionText;
        SetVisible(_phasePopup, true);

        // Start-player selection is a non-blocking notification: hide the dim/close and let
        // clicks pass through to the player panels beneath.
        bool isStartSelection = Session.Dialogs.IsStartPlayerSelectionActive;
        SetVisible(_closePhaseButton, !isStartSelection);
        _phasePopup.EnableInClassList("phase-popup--notification", isStartSelection);
        SetPickingThrough(_phasePopup, isStartSelection);
    }

    private void HidePhase() => SetVisible(_phasePopup, false);

    private void ShowMessage(string title, string message)
    {
        _messageTitle.text = title;
        _messageText.text = message;
        SetVisible(_messagePopup, true);
    }

    private void CloseMessage()
    {
        // Hide first: dismissing may immediately open the next message.
        SetVisible(_messagePopup, false);
        Session.DismissMessagePopup();
    }

    private static void SetVisible(VisualElement element, bool visible) =>
        element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

    // Recursively disables pointer picking so the notification never intercepts clicks.
    private static void SetPickingThrough(VisualElement element, bool passThrough)
    {
        element.pickingMode = passThrough ? PickingMode.Ignore : PickingMode.Position;
        foreach (VisualElement child in element.Children())
            SetPickingThrough(child, passThrough);
    }
}
