using System;

// A queue step that highlights boss shield icons and waits for the user to click one.
public class ShieldSelectionStep : IGameStep
{
    private readonly Action<DamageType> _onShieldSelected;

    public ShieldSelectionStep(Action<DamageType> onShieldSelected)
    {
        _onShieldSelected = onShieldSelected;
    }

    public void Execute(GameManager gameManager)
    {
        gameManager.Dialogs.BeginShieldSelection();
    }

    public void Select(DamageType shieldType)
    {
        _onShieldSelected?.Invoke(shieldType);
    }
}
