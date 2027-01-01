using System;
using System.Collections.Generic;

// Owns the state of the two UI dialogs (phase instructions and generic messages) and
// raises events when the UI should show them. State survives UI reloads so a popup is
// never lost when PanelRenderer rebuilds its visual tree.
public class GameDialogs
{
    public bool HasActivePhasePopup { get; private set; }
    public GamePhase ActivePopupPhase { get; private set; }
    public string ActivePopupText { get; private set; }
    public bool HasActiveMessagePopup { get; private set; }
    public string ActiveMessageTitle { get; private set; }
    public string ActiveMessageText { get; private set; }

    // The answers to choose from. Empty for a message that is only acknowledged.
    public IReadOnlyList<string> ActiveOptions { get; private set; } = Array.Empty<string>();
    public BossSymbol ActiveSymbol { get; private set; }

    // What the open choice or selection of a hero is about.
    public Question ActiveQuestion { get; private set; } = Question.None;

    // True if the players may simply show the next card instead of confirming the message.
    public bool CanContinueWithCard { get; private set; }
    public bool IsChoosing => HasActiveMessagePopup && ActiveOptions.Count > 0;

    public bool IsSelectingPlayer { get; private set; }
    public bool IsSelectingShield { get; private set; }
    // What the open selection is for, or null if a message has already told.
    public string SelectionPrompt { get; private set; }
    public bool IsStartPlayerSelectionActive { get; set; }

    // The hero who has to answer the open question or selection, or null if everybody may. Only
    // matters if every player has their own screen.
    public Player DecidingHero { get; private set; }

    // The cards a hero has to choose from, or null.
    public CardSelection ActiveCardSelection { get; private set; }

    public event Action OnCardSelectionChanged;
    public event Action<GamePhase, string> OnPhasePopupRequested;
    public event Action OnPhasePopupDismissed;
    public event Action<string, string> OnMessagePopupRequested;
    public event Action OnMessageDismissed;
    public event Action<bool> OnPlayerSelectionChanged;
    public event Action<bool> OnShieldSelectionChanged;

    public void RequestPhasePopup(GamePhase phase, string instructionText)
    {
        HasActivePhasePopup = true;
        ActivePopupPhase = phase;
        ActivePopupText = instructionText;
        OnPhasePopupRequested?.Invoke(phase, instructionText);
    }

    public void DismissPhasePopup()
    {
        HasActivePhasePopup = false;
        OnPhasePopupDismissed?.Invoke();
    }

    public void RequestMessage(string title, string message, BossSymbol symbol = BossSymbol.None, bool canContinueWithCard = false) =>
        Request(title, message, Array.Empty<string>(), symbol, canContinueWithCard, null, Question.None);

    public void RequestChoice(string title, string message, IReadOnlyList<string> options, BossSymbol symbol = BossSymbol.None,
        Player hero = null, Question question = null) => Request(title, message, options, symbol, false, hero, question);

    private void Request(string title, string message, IReadOnlyList<string> options, BossSymbol symbol, bool canContinueWithCard, Player hero, Question question)
    {
        ActiveQuestion = question ?? Question.None;
        DecidingHero = hero;
        ActiveSymbol = symbol;
        CanContinueWithCard = canContinueWithCard;
        ActiveOptions = options;
        HasActiveMessagePopup = true;
        ActiveMessageTitle = title;
        ActiveMessageText = message;
        OnMessagePopupRequested?.Invoke(title, message);
    }

    public void DismissMessage()
    {
        HasActiveMessagePopup = false;
        OnMessageDismissed?.Invoke();
    }

    // Withdraws every open dialog and selection (used when the fight ends).
    public void CloseAll()
    {
        IsStartPlayerSelectionActive = false;
        HasActiveMessagePopup = false;
        if (HasActivePhasePopup)
            DismissPhasePopup();
        if (IsSelectingPlayer)
            EndPlayerSelection();
        if (IsSelectingShield)
            EndShieldSelection();
        if (ActiveCardSelection != null)
            EndCardSelection();
    }

    public void BeginCardSelection(CardSelection selection)
    {
        DecidingHero = selection.Player;
        ActiveCardSelection = selection;
        OnCardSelectionChanged?.Invoke();
    }

    public void EndCardSelection()
    {
        ActiveCardSelection = null;
        OnCardSelectionChanged?.Invoke();
    }

    public void BeginPlayerSelection(string prompt = null, Player hero = null, Question question = null)
    {
        ActiveQuestion = question ?? Question.None;
        DecidingHero = hero;
        SelectionPrompt = prompt;
        IsSelectingPlayer = true;
        OnPlayerSelectionChanged?.Invoke(true);
    }

    public void EndPlayerSelection()
    {
        IsSelectingPlayer = false;
        OnPlayerSelectionChanged?.Invoke(false);
    }

    public void BeginShieldSelection(string prompt = null, Player hero = null)
    {
        DecidingHero = hero;
        SelectionPrompt = prompt;
        IsSelectingShield = true;
        OnShieldSelectionChanged?.Invoke(true);
    }

    public void EndShieldSelection()
    {
        IsSelectingShield = false;
        OnShieldSelectionChanged?.Invoke(false);
    }
}
