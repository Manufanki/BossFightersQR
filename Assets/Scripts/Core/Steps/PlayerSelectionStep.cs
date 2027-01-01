using System;

// A queue step that highlights player panels and waits for the user to click one.
public class PlayerSelectionStep : IGameStep
{
    private readonly Action<Player> _onPlayerSelected;

    private readonly Func<Player, bool> _canSelect;
    private readonly string _prompt;

    // The hero whose player chooses, or null if everybody may.
    public Player Hero { get; set; }
    public Question Question { get; set; }

    // Without canSelect every player may be chosen. The prompt is shown during the selection if
    // no message announced it.
    public PlayerSelectionStep(Action<Player> onPlayerSelected, Func<Player, bool> canSelect = null, string prompt = null)
    {
        _prompt = prompt;
        _canSelect = canSelect;
        _onPlayerSelected = onPlayerSelected;
    }

    public void Execute(GameSession session)
    {
        session.Dialogs.BeginPlayerSelection(session.OnlyNecessaryMessages ? _prompt : null, Hero, Question);
    }

    public bool CanSelect(Player player) => _canSelect == null || _canSelect(player);

    public void Select(Player player)
    {
        _onPlayerSelected?.Invoke(player);
    }
}
