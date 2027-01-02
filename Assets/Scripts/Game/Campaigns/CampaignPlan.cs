using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What a campaign consists of. Bosses and cards are only named, so a change in their editors also
// changes the campaign. Classes because JsonUtility stores them.
[Serializable]
public class CampaignPlan
{
    public const int MostStages = 20;
    public const int MostCardsPerHero = 3;

    public string title = string.Empty;
    public string description = string.Empty;
    public StoryPicture cover = new StoryPicture();
    // The rank of the heroes before the first stage. It rises with every defeated boss.
    public int startRank;
    public int cardsPerHero = 1;
    // True: the heroes own startItems and the items of the chests, nothing else. False: they also get
    // the items of the game with their rank.
    public bool choosesItems;
    // The asset names of the items the heroes own from the beginning.
    public List<string> startItems = new List<string>();
    public List<StoryPage> intro = new List<StoryPage>();
    public List<CampaignStage> stages = new List<CampaignStage>();

    public IEnumerable<StoryPage> Pages => intro.Concat(stages.SelectMany(stage => stage.before.Concat(stage.after)));
    public IEnumerable<StoryPicture> Pictures => Pages.Select(page => page.picture).Prepend(cover);

    // Everything the heroes can get, by its asset name.
    public IEnumerable<string> CardNames => startItems.Concat(stages.SelectMany(stage => stage.loot));

    // The stage whose chest has the card, or -1.
    public int FindChest(string card) => stages.FindIndex(stage => stage.loot.Contains(card));

    // There is only one of everything, so it leaves its old place.
    public void RemoveCard(string card)
    {
        startItems.Remove(card);
        foreach (CampaignStage stage in stages)
            stage.loot.Remove(card);
    }

    public bool IsLast(CampaignStage stage) => stages.Count > 0 && stages[stages.Count - 1] == stage;

    public CampaignPlan Copy() => JsonUtility.FromJson<CampaignPlan>(JsonUtility.ToJson(this));
}

// One fight with the story around it.
[Serializable]
public class CampaignStage
{
    // Saves refer to it, so stages can be moved.
    public string id = string.Empty;
    public string title = string.Empty;
    public List<StoryPage> before = new List<StoryPage>();
    public List<StoryPage> after = new List<StoryPage>();
    // The asset name of a boss of the game or of the players. Empty: not chosen yet.
    public string boss = string.Empty;
    // The asset names of the cards in the chest.
    public List<string> loot = new List<string>();

    public static CampaignStage Create() => new CampaignStage { id = Guid.NewGuid().ToString("N").Substring(0, 12) };
}

[Serializable]
public class StoryPage
{
    public const int MostLetters = 400;

    public string text = string.Empty;
    public StoryPicture picture = new StoryPicture();
}

// A place and somebody in front of it, or an uploaded picture.
[Serializable]
public class StoryPicture
{
    // Stands for the boss of the stage and its place. Outside of a stage for the last boss.
    public const string StageBoss = "*";

    // The place, by the asset name of the boss who lives there.
    public string scene = StageBoss;
    // A boss by its asset name. Empty: nobody.
    public string figure = string.Empty;
    public BossPicture upload = new BossPicture();

    public bool IsUploaded => upload.file.Length > 0;
}
