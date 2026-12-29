using UnityEngine;

// What the menu asks the fight scene to play. It stays set after the fight, so the menu can
// return to the same table and campaign. Null if the fight scene was opened directly; the
// fight then uses the Inspector data.
public sealed class FightRequest
{
    public static FightRequest Current { get; set; }

    public Party Party;
    public CampaignData Campaign;
    public BossData Boss;
    public Difficulty Difficulty;

    // Static fields survive entering Play Mode without a domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Current = null;
}
