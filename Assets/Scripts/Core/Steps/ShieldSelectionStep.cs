using System;

// A queue step that highlights boss shield icons and waits for the user to click one.
public class ShieldSelectionStep : IGameStep
{
    private readonly Action<ShieldType> _onShieldSelected;
    private readonly string _prompt;

    // The prompt is shown during the selection if no message announced it.
    public ShieldSelectionStep(Action<ShieldType> onShieldSelected, string prompt = null)
    {
        _prompt = prompt;
        _onShieldSelected = onShieldSelected;
    }

    public void Execute(GameSession session)
    {
        session.Dialogs.BeginShieldSelection(session.OnlyNecessaryMessages ? _prompt : null);
    }

    public void Select(ShieldType shieldType)
    {
        _onShieldSelected?.Invoke(shieldType);
    }
}
