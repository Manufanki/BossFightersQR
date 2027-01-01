using System;
using System.Linq;

// Everything the players can do in a fight.
public enum FightAction
{
    DismissPhase,
    DismissMessage,
    ChooseOption,
    ChooseCards,
    ChoosePlayer,
    ChooseShield,
    PlayHandCard,
    PlayRandomCard,
    PlayFromPile,
    UseItem,
    SkipAction,
    ScanCard,
    SetHealth,
    SetTokens,
    GiveUp
}

// One tap of a player. The rules and a seed decide everything else, so the same moves lead to the
// same fight on every device. A class because JsonUtility sends it.
[Serializable]
public class FightMove
{
    public FightAction action;

    // The answer, the number of the hero, the shield or the card. Depends on the action.
    public int number;
    public int value;
    public int[] cards = Array.Empty<int>();
    public string card = string.Empty;

    // How many moves the player had seen. Online a move only counts if nobody was faster.
    public int step;

    // What the fight looked like to the player, see GetCheck.
    public int check;

    public static FightMove Of(FightAction action, int number = 0) => new FightMove { action = action, number = number };
    public static FightMove Play(FightAction action, string card) => new FightMove { action = action, card = card };
    public static FightMove Correct(Player player, int health) => new FightMove { action = FightAction.SetHealth, number = player.PlayerNumber, value = health };
    public static FightMove Correct(Player player, StatusEffectType token, int count) =>
        new FightMove { action = FightAction.SetTokens, number = player.PlayerNumber, value = count, cards = new[] { (int)token } };

    // Returns whether the move was possible.
    public bool Apply(GameSession game)
    {
        switch (action)
        {
            case FightAction.DismissPhase:
                // The start player is chosen by a tap on a hero.
                if (!game.Dialogs.HasActivePhasePopup || game.Dialogs.IsStartPlayerSelectionActive)
                    return false;
                game.DismissPhasePopup();
                return true;
            case FightAction.DismissMessage:
                if (!game.Dialogs.HasActiveMessagePopup)
                    return false;
                game.DismissMessagePopup();
                return true;
            case FightAction.ChooseOption:
                if (!game.Dialogs.IsChoosing || number < 0 || number >= game.Dialogs.ActiveOptions.Count)
                    return false;
                game.ChooseOption(number);
                return true;
            case FightAction.ChooseCards:
                return game.Dialogs.ActiveCardSelection != null && game.ChooseCards(cards);
            case FightAction.ChoosePlayer:
                if (!(FindPlayer(game) is Player chosen) || !game.Dialogs.IsSelectingPlayer && !game.Dialogs.IsStartPlayerSelectionActive)
                    return false;
                game.HandlePlayerPanelClicked(chosen);
                return true;
            case FightAction.ChooseShield:
                return Enum.IsDefined(typeof(ShieldType), number) && game.TrySelectShieldTarget((ShieldType)number);
            case FightAction.PlayHandCard:
                return game.UsesVirtualCards(game.CurrentPlayer)
                    && game.Table[game.CurrentPlayer].Hand.FirstOrDefault(entry => entry.name == card) is CardData handCard && game.Table.PlayFromHand(handCard);
            case FightAction.PlayRandomCard:
                return game.Table != null && game.Table.PlayRandomCard();
            case FightAction.PlayFromPile:
                return game.Table != null && game.Table.PlayFromPile();
            case FightAction.UseItem:
                return game.Table?.Items.FirstOrDefault(entry => entry.name == card) is CardData item && game.Table.UseItem(item);
            case FightAction.SkipAction:
                return game.Table != null && game.Table.SkipAction();
            case FightAction.ScanCard:
                return game.ContinueToNextCard() && game.UseCardByQrId(card);
            case FightAction.SetHealth:
                // Stops at 1, so a correction never ends the fight.
                FindPlayer(game)?.SetHealth(Math.Max(1, value));
                return true;
            case FightAction.SetTokens:
                if (cards.Length != 1)
                    return false;
                FindPlayer(game)?.SetTokens((StatusEffectType)cards[0], value);
                return true;
            case FightAction.GiveUp:
                game.ReportDefeat();
                return true;
            default:
                return false;
        }
    }

    private Player FindPlayer(GameSession game) => game.Players.FirstOrDefault(player => player.PlayerNumber == number);

    // The hero whose player has to make this move, or null if everybody may.
    public Player GetActingHero(GameSession game)
    {
        switch (action)
        {
            case FightAction.ChooseOption:
            case FightAction.ChooseCards:
            case FightAction.ChoosePlayer:
            case FightAction.ChooseShield:
                return game.Dialogs.DecidingHero;
            case FightAction.PlayHandCard:
            case FightAction.PlayRandomCard:
            case FightAction.PlayFromPile:
            case FightAction.UseItem:
            case FightAction.SkipAction:
            case FightAction.ScanCard:
                return game.CurrentPlayer;
            default:
                return null;
        }
    }

    // A number that differs if two devices no longer show the same fight.
    public static int GetCheck(GameSession game)
    {
        unchecked
        {
            int check = 17;
            void Add(int value) => check = check * 31 + value;
            Add(game.Round);
            Add((int)game.CurrentPhase);
            Add(game.Boss.CurrentHP);
            Add(game.CurrentPlayer?.PlayerNumber ?? 0);
            foreach (Player player in game.Players)
            {
                Add(player.Health);
                Add(player.ActionsRemaining);
                if (!game.UsesVirtualCards(player))
                    continue;
                CardPiles piles = game.Table[player];
                Add(piles.DrawPile.Count);
                foreach (CardData entry in piles.Hand)
                    foreach (char letter in entry.name)
                        Add(letter);
            }
            return check;
        }
    }
}
