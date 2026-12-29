using System;

// A queue step that highlights player panels and waits for the user to click one.
public class PlayerSelectionStep : IGameStep
{
    private readonly Action<Player> _onPlayerSelected;

    private readonly Func<Player, bool> _canSelect;

    // Without canSelect every player may be chosen.
    public PlayerSelectionStep(Action<Player> onPlayerSelected, Func<Player, bool> canSelect = null)
    {
        _canSelect = canSelect;
        _onPlayerSelected = onPlayerSelected;
    }

    public void Execute(GameSession session)
    {
        session.Dialogs.BeginPlayerSelection();
    }

    public bool CanSelect(Player player) => _canSelect == null || _canSelect(player);

    public void Select(Player player)
    {
        _onPlayerSelected?.Invoke(player);
    }
}
