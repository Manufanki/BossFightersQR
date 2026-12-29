using System.Collections.Generic;
using UnityEngine;

// Every campaign the overview offers.
[CreateAssetMenu(fileName = "CampaignLibrary", menuName = "BossFightersQR/Campaign Library")]
public class CampaignLibrary : ScriptableObject
{
    public List<CampaignData> campaigns = new List<CampaignData>();
}
