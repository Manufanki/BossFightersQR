using System;
using System.Linq;

// A fight that several devices play together. Each of them runs its own GameSession with the same
// seed, and the log of the lobby tells all of them the same moves in the same order.
public sealed class OnlineFight : IFightControl
{
    private readonly OnlineLobby _lobby;
    private readonly LobbyFight _fight;
    private readonly GameSession _game;
    private int _played;
    private bool _isReporting;

    public bool IsOnline => true;

    // True if this device computed another fight than the sender of a move, for example because one
    // of them still runs an old version of the game.
    public bool IsOutOfStep { get; private set; }
    public bool HasConnection => _lobby.Error.Length == 0;

    public event Action OnChanged;

    // Starts the fight and plays everything that has already happened, before any view listens.
    public OnlineFight(OnlineLobby lobby, LobbyFight fight, GameSession game)
    {
        _lobby = lobby;
        _fight = fight;
        _game = game;
        _game.Start();
        Settle();
        CatchUp();
    }

    public bool Controls(Player player) => player == null || player.Seat.HasValue && _lobby.IsMine(player.Seat.Value);

    public bool Submit(FightMove move)
    {
        // The result stays on every screen until its players have read it.
        if (_game.IsGameOver)
            return move.Apply(_game);

        // One tap at a time, and only after everything before it.
        if (_lobby.IsSending || !Controls(move.GetActingHero(_game)))
            return false;

        move.step = _fight.Moves.Count;
        move.check = FightMove.GetCheck(_game);
        _lobby.Send(LobbyEntryKind.Move, move);
        return true;
    }

    // Call when the lobby has changed.
    public void CatchUp()
    {
        while (_played < _fight.Moves.Count)
            Play(_fight.Moves[_played++]);

        if (_game.IsGameOver && !_isReporting && _lobby.State.Fight == _fight)
        {
            _isReporting = true;
            _lobby.Send(LobbyEntryKind.Finish, new LobbyFightEnd { fight = _fight.Id, isVictory = _game.Outcome == GameOutcome.Victory });
        }
        OnChanged?.Invoke();
    }

    private void Play(LobbyFight.Move move)
    {
        if (_game.IsGameOver)
            return;

        IsOutOfStep |= move.Value.check != FightMove.GetCheck(_game);
        Player hero = move.Value.GetActingHero(_game);
        if (hero == null || hero.Seat.HasValue && move.Seats.Contains(hero.Seat.Value))
            move.Value.Apply(_game);
        Settle();
    }

    // Locally one phase per frame follows the other. Here the next move must find the same fight on
    // every device, however fast it is.
    private void Settle()
    {
        while (_game.Tick())
        {
        }
    }
}
