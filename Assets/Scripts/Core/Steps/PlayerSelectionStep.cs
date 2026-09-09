using System;

// A queue step that highlights player panels and waits for the user to click one.
public class PlayerSelectionStep : IGameStep
{
    private readonly Action<Player> _onPlayerSelected;

    public PlayerSelectionStep(Action<Player> onPlayerSelected)
    {
        _onPlayerSelected = onPlayerSelected;
    }

    public void Execute(GameManager gameManager)
    {
        gameManager.Dialogs.BeginPlayerSelection();
    }

    public void Select(Player player)
    {
        _onPlayerSelected?.Invoke(player);
    }
}
