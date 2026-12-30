using System;
using System.Collections.Generic;

// Owns the Action phase playing order: round-robin turns, extra turns granted by card
// effects, and consuming player actions. Turns form a stack: the round-robin turn at the
// bottom, extra turns above it. The active player itself is tracked by GameSession; this
// class only decides who plays next.
public class ActionPhase : IGamePhase
{
    private readonly int _actionsPerPlayer;
    private readonly string _startPlayerPrompt;
    private readonly IReadOnlyList<Player> _players;
    private readonly Stack<Turn> _turns = new Stack<Turn>();
    private int _roundRobinIndex;

    public GamePhase PhaseId => GamePhase.Action;
    public bool IsComplete { get; private set; }

    // One turn: the player taking it, additional actions granted during it (Lightning),
    // and for extra turns the callback that resumes the card that granted the turn.
    private sealed class Turn
    {
        public Player Player;
        public int ExtraActions;
        public Action OnFinished;

        // How the next card of this turn is played.
        public CardPlay NextPlay;

        // Whether an attack already cost the boss health in this turn (ability of the troll).
        public bool HasWounded;
    }

    public ActionPhase(IReadOnlyList<Player> players, int actionsPerPlayer, string startPlayerPrompt)
    {
        if (players == null || players.Count == 0)
            throw new ArgumentException("ActionPhase requires at least one player.", nameof(players));

        _actionsPerPlayer = actionsPerPlayer;
        _startPlayerPrompt = startPlayerPrompt;
        _players = players;
    }

    public void Enter(GameSession session)
    {
        IsComplete = false;
        _roundRobinIndex = 0;
        _turns.Clear();

        foreach (Player player in _players)
            player.StartRound(_actionsPerPlayer);

        // Wait for the players to choose who starts; the notification closes on a panel click.
        session.BeginActionPhase(_startPlayerPrompt);
    }

    // Runs once a start player is active, so triggers of this phase can target them.
    public void Execute(GameSession session)
    {
        session.RevealCurses();
        session.RemindOfPanic();
        session.RaisePhaseTriggers(PhaseId);
    }

    // The phase ends when all actions are used, not when no popup is open.
    public void OnIdle()
    {
    }

    // Consumes one action of the current turn. The player keeps the turn while it has unused
    // extra actions; a finished extra turn hands control back to the card that granted it.
    public void PerformAction(GameSession session)
    {
        if (IsComplete || _turns.Count == 0)
            return;

        Turn turn = _turns.Peek();
        turn.Player.UseAction();
        session.Log($"{turn.Player.DisplayName} used an action ({turn.Player.ActionsRemaining} left).");

        if (turn.ExtraActions > 0 && turn.Player.HasActionsRemaining)
        {
            turn.ExtraActions--;
            session.Log($"{turn.Player.DisplayName} takes an additional action ({turn.Player.ActionsRemaining} left).");
            return;
        }

        if (_turns.Count > 1)
        {
            _turns.Pop();
            session.Log($"{turn.Player.DisplayName} finished their extra turn.");
            session.SetCurrentPlayer(_turns.Peek().Player);
            turn.OnFinished?.Invoke();
            return;
        }

        AdvanceToNextPlayer(session);
    }

    // Lightning: the current turn lasts the given number of actions longer.
    public void GrantExtraActions(Player player, int count)
    {
        if (count <= 0 || _turns.Count == 0)
            return;

        player.AddActions(count);
        _turns.Peek().ExtraActions += count;
    }

    // How the next card will be played.
    public CardPlay NextPlay => _turns.Count > 0 ? _turns.Peek().NextPlay : default;

    // Only the first card of an extra turn may come from a pile.
    public CardPlay TakeNextPlay()
    {
        if (_turns.Count == 0)
            return default;

        CardPlay play = _turns.Peek().NextPlay;
        _turns.Peek().NextPlay = default;
        return play;
    }

    // True once per turn. Extra turns a player gives themselves belong to the same turn.
    public bool TryClaimFirstWound()
    {
        if (_turns.Count == 0 || _turns.Peek().HasWounded)
            return false;

        Player player = _turns.Peek().Player;
        foreach (Turn turn in _turns)
        {
            if (turn.Player != player)
                break;
            turn.HasWounded = true;
        }
        return true;
    }

    // Starts an extra turn: the target gets one granted action and becomes active now. The
    // round-robin position is untouched; onFinished runs once the turn is over.
    public void BeginExtraTurn(GameSession session, Player target, Action onFinished, CardPlay play = default)
    {
        target.AddActions(1);
        bool isSameTurn = _turns.Count > 0 && _turns.Peek().Player == target;
        _turns.Push(new Turn
        {
            Player = target,
            OnFinished = onFinished,
            NextPlay = play,
            HasWounded = isSameTurn && _turns.Peek().HasWounded
        });
        session.SetCurrentPlayer(target);
        session.Log($"{target.DisplayName} takes an extra turn.");
    }

    private void AdvanceToNextPlayer(GameSession session)
    {
        _turns.Clear();

        if (AllPlayersDone())
        {
            IsComplete = true;
            session.Heroes.DiscardTemporaryCurses();
            session.Log("All players have used their actions.");
            return;
        }

        do
        {
            _roundRobinIndex = (_roundRobinIndex + 1) % _players.Count;
        }
        while (!_players[_roundRobinIndex].HasActionsRemaining);

        Player next = _players[_roundRobinIndex];
        _turns.Push(new Turn { Player = next });
        session.SetCurrentPlayer(next);
        session.Log($"{next.DisplayName}'s turn ({next.ActionsRemaining} actions left).");
    }

    private int IndexOf(Player player)
    {
        for (int i = 0; i < _players.Count; i++)
        {
            if (_players[i] == player)
                return i;
        }
        return 0;
    }

    // Sets the player who starts the round (chosen by clicking their panel at phase start).
    public void SetStartingPlayer(GameSession session, Player player)
    {
        _roundRobinIndex = IndexOf(player);
        _turns.Clear();
        _turns.Push(new Turn { Player = player });
        session.SetCurrentPlayer(player);
        session.Log($"{player.DisplayName} starts the round ({player.ActionsRemaining} actions left).");
    }

    private bool AllPlayersDone()
    {
        foreach (Player player in _players)
        {
            if (player.HasActionsRemaining)
                return false;
        }

        return true;
    }
}
