using System.Collections.Generic;
using UnityEngine;

// The headings of the overview, in the order they are shown.
public enum CampaignCategory
{
    Event,
    Campaign,
    Challenge
}

// Bosses that are fought one after the other.
[CreateAssetMenu(fileName = "NewCampaign", menuName = "BossFightersQR/Campaign")]
public class CampaignData : ScriptableObject
{
    public string title;
    public CampaignCategory category = CampaignCategory.Campaign;
    [Tooltip("Wide picture for the overview.")]
    public Texture2D banner;
    [Tooltip("Upright picture behind the list of bosses.")]
    public Texture2D backdrop;
    [Tooltip("Stars the group needs to open this campaign. Each defeated boss is worth one star.")]
    public int requiredStars;
    public List<CampaignBoss> bosses = new List<CampaignBoss>();
}

[System.Serializable]
public class CampaignBoss
{
    public BossData boss;
    [Tooltip("Stars the group needs to fight this boss.")]
    public int requiredStars;
}
