using System;

// How the players at this screen act in the fight: directly, or together with others online.
public interface IFightControl
{
    bool IsOnline { get; }

    // Whether the players at this screen play this hero, and may see their cards. Null stands for
    // everybody.
    bool Controls(Player player);

    // Returns whether the move was made, or online, sent.
    bool Submit(FightMove move);

    // Raised when other players take over a hero or the connection changes.
    event Action OnChanged;
}

// Everybody sits around the same screen.
public sealed class LocalFightControl : IFightControl
{
    private readonly GameSession _game;

    public LocalFightControl(GameSession game)
    {
        _game = game;
    }

    public bool IsOnline => false;
    public bool Controls(Player player) => true;
    public bool Submit(FightMove move) => move.Apply(_game);

    public event Action OnChanged { add { } remove { } }
}
