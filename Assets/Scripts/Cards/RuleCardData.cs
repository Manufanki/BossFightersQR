using UnityEngine;

// A rule card that explains symbols or status effects. It has no QR code.
[CreateAssetMenu(fileName = "NewRuleCard", menuName = "BossFightersQR/Rule Card Data")]
public class RuleCardData : ScriptableObject
{
    public string cardName;
    [TextArea(3, 12)] public string description;
}
