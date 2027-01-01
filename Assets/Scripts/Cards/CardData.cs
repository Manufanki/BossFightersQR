using System.Collections.Generic;
using UnityEngine;

// A scanned QR card's data, used as the action it performs when played in the Action Phase.
[CreateAssetMenu(fileName = "NewCard", menuName = "BossFightersQR/Card Data")]
public class CardData : ScriptableObject
{
    public string cardName;
    [TextArea] public string description;
    [Tooltip("The exact string encoded in the card's QR code.")]
    public string qrId;
    public HeroType heroType;
    public ClassType classType;
    [Tooltip("Items lie beside the device. They are used instead of played, so rules about cards ignore them.")]
    public bool isItem;
    [Tooltip("Items: the rank a group needs to own it.")]
    [Min(0)] public int fromRank;
    [Tooltip("Items: how often it can be used in a fight for every hero. 0 = without limit.")]
    [Min(0)] public int usesPerHero;
    [Tooltip("The played card is out of the game for the rest of the fight.")]
    public bool leavesFight;
    [Tooltip("Own drawing, shown while the heroes play with virtual cards.")]
    public Texture2D picture;
    [Tooltip("Loot: the number in the star. 0 for all other cards.")]
    [Min(0)] public int lootStars;
    [Tooltip("Effects resolve from top to bottom when this card is played.")]
    [SerializeReference] public List<CardEffect> effects = new List<CardEffect>();

    // In the language of the players. Rules and saves use the German fields.
    public string Title => IsMadeByPlayers ? cardName : Texts.Get(cardName);
    public string Text => IsMadeByPlayers ? description : Texts.Get(description);

    // Such a card stays in the language of its inventor.
    public bool IsMadeByPlayers { get; set; }

    // None as type stands for any type. Losses of life and poison do not count as attacks.
    public bool Contains(CardKind kind, DamageType type = DamageType.None)
    {
        bool Fits(DamageType actual) => actual.IsAttack() && (type == DamageType.None || actual == type);
        switch (kind)
        {
            case CardKind.Attack: return effects.Exists(effect => effect is AttackCardEffect attack && Fits(attack.damageType));
            case CardKind.Support: return effects.Exists(effect => effect is SupportCardEffect support && Fits(support.damageType));
            case CardKind.Protection: return effects.Exists(effect => effect is ProtectionCardEffect);
            default: return true;
        }
    }
}
