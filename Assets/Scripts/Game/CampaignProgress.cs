using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Which bosses the group has defeated and how, stored on the device. Every defeated boss is
// worth one star, whatever the difficulty.
public sealed class CampaignProgress
{
    private readonly string _keyPrefix;

    // Tests use their own prefix so they never touch the progress of the players.
    public CampaignProgress(string keyPrefix = "Progress.")
    {
        _keyPrefix = keyPrefix;
    }

    // Null if the boss was never defeated.
    public Difficulty? GetBestVictory(BossData boss)
    {
        int stored = PlayerPrefs.GetInt(Key(boss), 0);
        return stored > 0 ? (Difficulty)(stored - 1) : null;
    }

    public void RecordVictory(BossData boss, Difficulty difficulty)
    {
        if (GetBestVictory(boss) >= difficulty)
            return;

        PlayerPrefs.SetInt(Key(boss), (int)difficulty + 1);
        PlayerPrefs.Save();
    }

    public int CountStars(CampaignData campaign) => CountStars(new[] { campaign });

    // A boss that appears in several campaigns still counts once.
    public int CountStars(IEnumerable<CampaignData> campaigns) =>
        campaigns.SelectMany(campaign => campaign.bosses).Select(entry => entry.boss).Distinct()
            .Count(boss => GetBestVictory(boss).HasValue);

    // The asset name identifies a boss, so its display name may change.
    private string Key(BossData boss) => _keyPrefix + boss.name;
}
