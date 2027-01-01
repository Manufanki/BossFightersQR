using System.Collections.Generic;
using System.Linq;

// Builds the same GameSession on every device from what the lobby says about the fight.
public static class OnlineFightSetup
{
    public static GameSession Create(LobbyFight fight, BossData boss, IReadOnlyCollection<CardData> cards, IEnumerable<CurseCardData> curses,
        HeroCardRegistry heroCards, PhaseInstructions instructions, int actionsPerPlayer)
    {
        var party = new Party();
        party.Load(fight.Members);
        List<Player> players = party.CreatePlayers(fight.Rank, heroCards);
        List<IReadOnlyList<CardData>> decks = party.Members
            .Select(member => member.usesPrintedCards ? null : (IReadOnlyList<CardData>)HeroDeck.Build(member, cards, fight.Rank)).ToList();
        var random = new SystemRandom(fight.Start.seed);
        return new GameSession(new GameSetup
        {
            Boss = boss,
            Difficulty = fight.Start.difficulty,
            Players = players,
            Cards = cards,
            Curses = curses,
            ActionsPerPlayer = actionsPerPlayer,
            // Nobody else would see the counters of a player.
            TrackHeroes = true,
            CardTable = decks.Exists(deck => deck != null) ? new VirtualTable(players, decks, cards, fight.Rank, random) : null,
            Random = random,
            OnlyNecessaryMessages = fight.Start.onlyNecessaryMessages,
            PhaseInstructions = instructions
        });
    }
}
