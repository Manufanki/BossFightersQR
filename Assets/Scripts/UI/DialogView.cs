using System.Collections.Generic;
using UnityEngine.UIElements;

// The phase instructions and the messages, both shown as a banner with a check mark. Their state lives in GameDialogs, so an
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
    private readonly VisualElement _messageOptions;
    private readonly Button _closeMessageButton;

    public DialogView(VisualElement root, GameSession session) : base(session)
    {
        _phasePopup = root.Q<VisualElement>("phase-popup");
        _phaseTitle = root.Q<Label>("phase-popup-title");
        _phaseMessage = root.Q<Label>("phase-popup-message");
        _closePhaseButton = root.Q<Button>("close-phase-popup-button");
        _messagePopup = root.Q<VisualElement>("message-popup");
        _messageTitle = root.Q<Label>("message-popup-title");
        _messageText = root.Q<Label>("message-popup-text");
        _messageOptions = root.Q("message-popup-options");
        _closeMessageButton = root.Q<Button>("close-message-popup-button");

        GameDialogs dialogs = session.Dialogs;
        Bind(() => _closePhaseButton.clicked += session.DismissPhasePopup, () => _closePhaseButton.clicked -= session.DismissPhasePopup);
        Bind(() => _closeMessageButton.clicked += CloseMessage, () => _closeMessageButton.clicked -= CloseMessage);
        Bind(() => dialogs.OnPhasePopupRequested += ShowPhase, () => dialogs.OnPhasePopupRequested -= ShowPhase);
        Bind(() => dialogs.OnPhasePopupDismissed += HidePhase, () => dialogs.OnPhasePopupDismissed -= HidePhase);
        Bind(() => dialogs.OnMessagePopupRequested += ShowMessage, () => dialogs.OnMessagePopupRequested -= ShowMessage);

        Wiggle(_closePhaseButton);
        Wiggle(_closeMessageButton);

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
        _phaseTitle.text = GameText.GetTitle(phase);
        _phaseMessage.text = instructionText;
        SetVisible(_phasePopup, true);

        // The start player is chosen by a tap on a hero, not by the check mark.
        SetVisible(_closePhaseButton, !Session.Dialogs.IsStartPlayerSelectionActive);
    }

    // Draws attention to the check mark. USS animates each step.
    private void Wiggle(Button button)
    {
        IVisualElementScheduledItem animation = null;
        Bind(() => animation = button.schedule.Execute(() => button.ToggleInClassList("confirm-button--tilted")).Every(700),
            () => animation.Pause());
    }

    private void HidePhase() => SetVisible(_phasePopup, false);

    private void ShowMessage(string title, string message)
    {
        _messageTitle.text = title;
        _messageText.text = message;
        ShowOptions(Session.Dialogs.ActiveOptions);
        SetVisible(_messagePopup, true);
    }

    // A question has one button per answer instead of the check mark.
    private void ShowOptions(IReadOnlyList<string> options)
    {
        SetVisible(_closeMessageButton, options.Count == 0);
        SetVisible(_messageOptions, options.Count > 0);
        _messageOptions.Clear();
        for (int i = 0; i < options.Count; i++)
        {
            int index = i;
            var button = new Button(() =>
            {
                SetVisible(_messagePopup, false);
                Session.ChooseOption(index);
            }) { name = "message-popup-option", text = options[i] };
            button.AddToClassList("message-option");
            _messageOptions.Add(button);
        }
    }

    private void CloseMessage()
    {
        // Hide first: dismissing may immediately open the next message.
        SetVisible(_messagePopup, false);
        Session.DismissMessagePopup();
    }
}
