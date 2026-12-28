using System;

// A queue step that highlights boss shield icons and waits for the user to click one.
public class ShieldSelectionStep : IGameStep
{
    private readonly Action<ShieldType> _onShieldSelected;

    public ShieldSelectionStep(Action<ShieldType> onShieldSelected)
    {
        _onShieldSelected = onShieldSelected;
    }

    public void Execute(GameSession session)
    {
        session.Dialogs.BeginShieldSelection();
    }

    public void Select(ShieldType shieldType)
    {
        _onShieldSelected?.Invoke(shieldType);
    }
}
