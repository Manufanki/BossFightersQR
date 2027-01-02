using System.Collections.Generic;

// Everything a fight needs to start. Built from Inspector data by GameSession, or directly
// by tests.
public class GameSetup
{
    public BossData Boss;
    public Difficulty Difficulty = Difficulty.Advanced;
    public IReadOnlyList<Player> Players;
    public IEnumerable<CardData> Cards;
    // Cards of the game the players do not own. Nobody can play them, but the app knows their names.
    public IEnumerable<CardData> MissingCards = new List<CardData>();
    // Items the heroes did not take along, or have not unlocked yet.
    public IEnumerable<CardData> LockedItems = new List<CardData>();
    public IEnumerable<CurseCardData> Curses = new List<CurseCardData>();
    public int ActionsPerPlayer = 3;

    // True if the app tracks hero health and tokens instead of the players.
    public bool TrackHeroes;

    // True if messages are left out whose content the screen shows anyway.
    public bool OnlyNecessaryMessages;

    // A VirtualTable for virtual cards. Null if the players move real cards.
    public ICardTable CardTable;

    public PhaseInstructions PhaseInstructions = new PhaseInstructions();
    public IRandom Random = new SystemRandom();
}
