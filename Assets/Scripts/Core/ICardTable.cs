// Whoever moves the cards when an effect says so. With real cards the players do it themselves, so
// there is none. VirtualTable is used for virtual cards; the simulation plays its own table.
public interface ICardTable
{
    // True if the players choose on the screen who draws. Then the effect asks them and only names
    // the chosen player, otherwise the table chooses.
    bool LetsPlayersChoose { get; }

    // False for a hero with printed cards among others with virtual ones: their player moves the cards.
    bool MovesCardsOf(Player player);

    // Negative: cards go back from the hand to the draw pile.
    void DrawByCard(Player player, Player previousTarget, TargetMode mode, int count);

    // What a special rule does with the cards of the player.
    void PrepareSpecial(Player player, SpecialRule rule);

    void MoveByBoss(Player player, BossCardAction action, int count);
    void GiveSlime(Player player, int count);
}
