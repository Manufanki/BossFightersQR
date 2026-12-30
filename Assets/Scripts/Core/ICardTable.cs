// Whoever moves the physical cards when an effect says so. In the app the players do it
// themselves, so there is none; the simulation plays the table as well.
public interface ICardTable
{
    // Negative: cards go back from the hand to the draw pile.
    void DrawByCard(Player player, Player previousTarget, TargetMode mode, int count);

    // A special rule that only the text of the card explains.
    void PrepareSpecial(string description);

    void MoveByBoss(Player player, BossCardAction action, int count);
    void GiveSlime(Player player, int count);
}
