using System.Collections.Generic;

// Everything a fight needs to start. Built from Inspector data by GameSession, or directly
// by tests.
public class GameSetup
{
    public BossData Boss;
    public Difficulty Difficulty = Difficulty.Advanced;
    public IReadOnlyList<Player> Players;
    public IEnumerable<CardData> Cards;
    public IEnumerable<CurseCardData> Curses = new List<CurseCardData>();
    public int ActionsPerPlayer = 3;

    // True if the app tracks hero health and tokens instead of the players.
    public bool TrackHeroes;

    // True if messages are left out whose content the screen shows anyway.
    public bool OnlyNecessaryMessages;

    // Null if real players move their cards.
    public ICardTable CardTable;

    public PhaseInstructions PhaseInstructions = new PhaseInstructions();
    public IRandom Random = new SystemRandom();
}
