using System;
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
    private readonly VisualElement _phaseSymbol;
    private readonly VisualElement _messageSymbol;
    private readonly Label _nextCardHint;

    public DialogView(VisualElement root, GameSession session, IFightControl control) : base(session, control)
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

        _phaseSymbol = root.Q("phase-popup-symbol");
        _messageSymbol = root.Q("message-popup-symbol");
        _nextCardHint = root.Q<Label>("next-card-hint");

        GameDialogs dialogs = session.Dialogs;
        BindClick(_closePhaseButton, () => Control.Submit(FightMove.Of(FightAction.DismissPhase)));
        BindClick(_closeMessageButton, () => Control.Submit(FightMove.Of(FightAction.DismissMessage)));
        Bind(() => dialogs.OnPhasePopupRequested += ShowPhase, () => dialogs.OnPhasePopupRequested -= ShowPhase);
        Bind(() => dialogs.OnPhasePopupDismissed += HidePhase, () => dialogs.OnPhasePopupDismissed -= HidePhase);
        Bind(() => dialogs.OnMessagePopupRequested += ShowMessage, () => dialogs.OnMessagePopupRequested -= ShowMessage);
        // Also when the next card confirms the message.
        Bind(() => dialogs.OnMessageDismissed += HideMessage, () => dialogs.OnMessageDismissed -= HideMessage);

        Wiggle(_closePhaseButton);
        Wiggle(_closeMessageButton);

        if (control.IsOnline)
        {
            Player decides = dialogs.DecidingHero;
            bool mayDecide = MayDecide;
            Action refreshOwner = () =>
            {
                bool hasChanged = dialogs.IsChoosing && decides == dialogs.DecidingHero && mayDecide != MayDecide;
                decides = dialogs.DecidingHero;
                mayDecide = MayDecide;
                if (hasChanged)
                    ShowMessage(dialogs.ActiveMessageTitle, dialogs.ActiveMessageText);
            };
            Bind(() => control.OnChanged += refreshOwner, () => control.OnChanged -= refreshOwner);
        }

        if (dialogs.HasActivePhasePopup)
            ShowPhase(dialogs.ActivePopupPhase, dialogs.ActivePopupText);
        else
            HidePhase();

        if (dialogs.HasActiveMessagePopup)
            ShowMessage(dialogs.ActiveMessageTitle, dialogs.ActiveMessageText);
        else
            HideMessage();
    }

    private void ShowPhase(GamePhase phase, string instructionText)
    {
        _phaseTitle.text = GameText.GetTitle(phase);
        _phaseMessage.text = instructionText;
        ShowSymbol(_phaseSymbol, GetSymbol(phase));
        SetVisible(_phasePopup, true);

        // The start player is chosen by a tap on a hero, not by the check mark.
        SetVisible(_closePhaseButton, !Session.Dialogs.IsStartPlayerSelectionActive);
    }

    private static BossSymbol GetSymbol(GamePhase phase)
    {
        switch (phase)
        {
            case GamePhase.Shield: return BossSymbol.Shield;
            case GamePhase.Attack: return BossSymbol.Attack;
            default: return BossSymbol.None;
        }
    }

    // The pictures are the symbol-... classes in BossFightStyle.uss.
    private static void ShowSymbol(VisualElement element, BossSymbol symbol)
    {
        SetVisible(element, symbol != BossSymbol.None);
        element.ClearClassList();
        element.AddToClassList("banner-symbol");
        element.AddToClassList($"symbol-{symbol.ToString().ToLowerInvariant()}");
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
        ShowSymbol(_messageSymbol, Session.Dialogs.ActiveSymbol);
        ShowHint();
        ShowOptions(Session.Dialogs.ActiveOptions);
        SetVisible(_messagePopup, true);
    }

    private void ShowHint()
    {
        string hint = string.Empty;
        if (Session.Dialogs.IsChoosing && !MayDecide)
            hint = Texts.Format($"{Session.Dialogs.DecidingHero.DisplayName} entscheidet ...");
        else if (Session.Dialogs.CanContinueWithCard && Control.Controls(Session.CurrentPlayer))
            hint = Session.UsesVirtualCards(Session.CurrentPlayer) ? Texts.Get("oder spielt die nächste Karte") : Texts.Get("oder zeigt die nächste Karte");
        _nextCardHint.text = hint;
        SetVisible(_nextCardHint, hint.Length > 0);
    }

    // A question has one button per answer instead of the check mark.
    private void ShowOptions(IReadOnlyList<string> options)
    {
        SetVisible(_closeMessageButton, options.Count == 0);
        SetVisible(_messageOptions, options.Count > 0);
        _messageOptions.Clear();
        if (!MayDecide)
            return;

        for (int i = 0; i < options.Count; i++)
        {
            int index = i;
            var button = new Button(() => Control.Submit(FightMove.Of(FightAction.ChooseOption, index))) { name = "message-popup-option", text = options[i] };
            button.AddToClassList("message-option");
            _messageOptions.Add(button);
        }
    }

    private void HideMessage() => SetVisible(_messagePopup, false);
}
