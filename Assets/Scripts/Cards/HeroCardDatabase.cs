using System.Collections.Generic;
using UnityEngine;

// The Inspector-authored catalog of every hero and class card, including all upgrades.
[CreateAssetMenu(fileName = "HeroCardDatabase", menuName = "BossFightersQR/Hero Card Database")]
public class HeroCardDatabase : ScriptableObject
{
    [SerializeField] private List<HeroCardData> cards = new List<HeroCardData>();

    public IReadOnlyList<HeroCardData> Cards => cards;
}
