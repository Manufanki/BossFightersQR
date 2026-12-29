using System.Collections.Generic;
using UnityEngine;

// The Inspector-authored catalog of the cards without a QR code: curses and rules.
[CreateAssetMenu(fileName = "ReferenceCardDatabase", menuName = "BossFightersQR/Reference Card Database")]
public class ReferenceCardDatabase : ScriptableObject
{
    [SerializeField] private List<CurseCardData> curses = new List<CurseCardData>();
    [SerializeField] private List<RuleCardData> rules = new List<RuleCardData>();

    public IReadOnlyList<CurseCardData> Curses => curses;
    public IReadOnlyList<RuleCardData> Rules => rules;
}
