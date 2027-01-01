using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// How far a group is in a campaign. It has its own rank, loot and decks, so playing a campaign never
// changes the group outside of it. Classes because JsonUtility stores them.
[Serializable]
public class CampaignProgress
{
    public string campaign = string.Empty;
    public string group = string.Empty;
    public int rank;
    public bool sawIntro;
    // The stages that were won, by their id.
    public List<BossVictory> victories = new List<BossVictory>();
    public List<CampaignHero> heroes = new List<CampaignHero>();

    // For the menu, which does not load a campaign from the server only to name it.
    public bool isOnline;
    public string title = string.Empty;
    public string picture = string.Empty;
    public string banner = string.Empty;
    public int stage;
    public int stages;
    public string changed = string.Empty;

    public bool HasBeaten(CampaignStage stage) => victories.Exists(victory => victory.boss == stage.id);
    public Difficulty? GetBestVictory(CampaignStage stage) => victories.Find(victory => victory.boss == stage.id)?.difficulty;

    public void RecordVictory(CampaignStage stage, int bossRank, Difficulty difficulty)
    {
        BossVictory known = victories.Find(victory => victory.boss == stage.id);
        if (known == null)
            victories.Add(new BossVictory { boss = stage.id, difficulty = difficulty });
        else if (difficulty > known.difficulty)
            known.difficulty = difficulty;
        rank = Math.Max(rank, Math.Min(HeroGroup.MaxRank, bossRank));
    }
}

// The deck of a hero in this campaign. It waits for them if they miss an evening.
[Serializable]
public class CampaignHero
{
    public HeroType hero;
    public ClassType heroClass;
    public List<string> leftOutCards = new List<string>();
    public List<string> loot = new List<string>();
}

// The campaigns all groups of this device have begun.
public sealed class CampaignProgressStore
{
    [Serializable]
    private class ProgressList
    {
        public List<CampaignProgress> campaigns = new List<CampaignProgress>();
    }

    public const string Key = "CampaignProgress";

    private readonly string _key;
    private readonly ProgressList _list;

    // Tests use their own key.
    public CampaignProgressStore(string key = Key)
    {
        _key = key;
        _list = JsonUtility.FromJson<ProgressList>(PlayerPrefs.GetString(key, "{}")) ?? new ProgressList();
    }

    // The last played campaign comes first.
    public IEnumerable<CampaignProgress> GetAll(string group) => _list.campaigns.Where(progress => progress.group == group).OrderByDescending(progress => progress.changed, StringComparer.Ordinal);

    public CampaignProgress Find(string group, string campaign) => _list.campaigns.Find(progress => progress.group == group && progress.campaign == campaign);

    public void Save(CampaignProgress progress)
    {
        _list.campaigns.RemoveAll(other => other.group == progress.group && other.campaign == progress.campaign);
        progress.changed = DateTime.UtcNow.ToString("s");
        _list.campaigns.Add(progress);
        Write();
    }

    public void Forget(string campaign)
    {
        if (_list.campaigns.RemoveAll(progress => progress.campaign == campaign) > 0)
            Write();
    }

    public void Forget(CampaignProgress progress)
    {
        _list.campaigns.Remove(progress);
        Write();
    }

    private void Write()
    {
        PlayerPrefs.SetString(_key, JsonUtility.ToJson(_list));
        PlayerPrefs.Save();
    }
}
