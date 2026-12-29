using UnityEngine;

// When a curse leaves the hero again.
public enum CurseDuration { UntilEndOfActionPhase, Immediate, UntilEndOfFight }

// A curse card. It has no QR code: the players draw it from the curse pile and follow its text.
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
}
