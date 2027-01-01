using UnityEngine;

// One hero or class card. Upgrades are cards of their own, although several of them share a QR
// code: the effect stays the same, only health and hand cards change. Exactly one of heroType
// and classType differs from All. A hero has the sum of both cards.
[CreateAssetMenu(fileName = "NewHeroCard", menuName = "BossFightersQR/Hero Card Data")]
public class HeroCardData : ScriptableObject
{
    public string cardName;
    [TextArea] public string description;
    [Tooltip("The exact string encoded in the card's QR code. Upgrades may share it.")]
    public string qrId;
    public HeroType heroType;
    public ClassType classType;
    [Tooltip("The number in the star at the bottom left: the rank a group needs for this card; 0 for the cards of the first game.")]
    [Min(0)] public int stars;
    [Min(0)] public int health;
    [Min(0)] public int handCards;

    // In the language of the players.
    public string Title => Texts.Get(cardName);

    public bool IsUpgrade => stars > 0;
}
