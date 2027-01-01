using UnityEngine;

// When a curse leaves the hero again.
public enum CurseDuration { UntilEndOfActionPhase, Immediate, UntilEndOfFight }

// What makes a curse hurt its hero.
public enum CurseRule
{
    // The players follow the text themselves.
    TextOnly,
    WhenRevealed,
    ForEachHandCard,
    WhenHurtByBossAttack,
    LowersHandLimit
}

// A curse card. It has no QR code. While the app tracks the heroes, it also draws the curses.
[CreateAssetMenu(fileName = "NewCurseCard", menuName = "BossFightersQR/Curse Card Data")]
public class CurseCardData : ScriptableObject
{
    public string cardName;
    [TextArea] public string description;
    [Tooltip("The number in the star at the bottom left.")]
    [Min(0)] public int stars;
    public CurseDuration duration;
    [Tooltip("How many identical cards the curse pile contains.")]
    [Min(1)] public int copies = 1;

    [Header("Rule")]
    public CurseRule rule;
    [Tooltip("Only used with ForEachHandCard: which hand cards count.")]
    public CardKind handCards;
    [Tooltip("The tokens the hero receives; None = the hero loses health.")]
    public StatusEffectType token;
    [Min(0)] public int amount;

    // Two curses change how the hero plays cards from their hand. Only their text says so.
    public bool ForcesRandomCard => rule == CurseRule.TextOnly && description.Contains("zufällige");
    public bool ForcesDiscard => rule == CurseRule.TextOnly && description.Contains("abwerfen");

    // In the language of the players.
    public string Title => Texts.Get(cardName);
    public string Text => Texts.Get(description);

    // The first line without the reminder when to discard the card.
    public string EffectText => Text.Split('\n')[0];
}
