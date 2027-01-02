using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A place and who stands in front of it, as textures of the same size. Either may be missing.
public struct StoryImage
{
    public Texture2D Scene;
    public Texture2D Figure;
}

// Where the bosses, cards and pictures of a campaign come from: the editors on this device, or a
// campaign of somebody else that brought everything along.
public sealed class CampaignSources
{
    public Func<string, BossData> FindStandardBoss;
    // The cards of the game.
    public IReadOnlyList<CardData> GameCards;
    public Func<string, CustomBoss> FindBoss;
    public Func<string, CustomCard> FindCard;
    public BossPictures BossPictures;
    public CardPictures CardPictures;
    public PictureCache StoryPictures;
    // Every picture of a campaign from the server. Null for campaigns of this device.
    public Func<string, byte[]> ReadPicture;
}

// A campaign with everything its plan refers to.
public sealed class CampaignContent
{
    private readonly CampaignSources _sources;
    private readonly Dictionary<string, CardData> _gameCards;

    public string Id { get; }
    public CampaignPlan Plan { get; }
    // Made by somebody else and not saved on this device.
    public bool IsOnline { get; }
    // The file of its picture in the list of the server, if it has one.
    public string Banner = string.Empty;
    public IReadOnlyList<CardData> GameCards => _sources.GameCards;
    public CardPictures CardPictures => _sources.CardPictures;
    public byte[] ReadPicture(string file) => _sources.ReadPicture?.Invoke(file);

    public CampaignContent(string id, CampaignPlan plan, CampaignSources sources, bool isOnline = false)
    {
        Id = id;
        Plan = plan;
        IsOnline = isOnline;
        _sources = sources;
        _gameCards = sources.GameCards.Where(card => card != null).GroupBy(card => card.name).ToDictionary(group => group.Key, group => group.First());
    }

    public CustomBoss FindCustomBoss(string name) => string.IsNullOrEmpty(name) ? null : _sources.FindBoss(name);

    // Without pictures, which take a while to draw. Null if it was deleted or never chosen.
    public BossData FindBoss(string name) => string.IsNullOrEmpty(name) ? null : FindCustomBoss(name)?.Data ?? _sources.FindStandardBoss(name);

    public BossData FindBoss(CampaignStage stage) => FindBoss(stage.boss);

    // Ready for the fight.
    public BossData PrepareBoss(CampaignStage stage)
    {
        if (FindCustomBoss(stage.boss) is CustomBoss custom)
            _sources.BossPictures.Apply(custom);
        return FindBoss(stage);
    }

    // Null if it was deleted.
    public CardData FindCard(string name)
    {
        if (!(_sources.FindCard(name) is CustomCard custom))
            return _gameCards.TryGetValue(name, out CardData card) ? card : null;
        _sources.CardPictures.Apply(custom);
        return custom.Data;
    }

    public List<CardData> GetLoot(CampaignStage stage) => stage.loot.Select(FindCard).Where(card => card != null).ToList();

    public List<CustomCard> GetOwnCards() => Plan.CardNames.Distinct().Select(_sources.FindCard).Where(card => card != null).ToList();

    // What lies on the table of heroes with this rank who have won these stages.
    public List<CardData> GetItems(IEnumerable<CampaignStage> won, int rank)
    {
        IEnumerable<CardData> found = Plan.startItems.Select(FindCard).Concat(won.SelectMany(GetLoot)).Where(card => card != null && card.isItem);
        return VirtualTable.Sort(Plan.choosesItems ? found.Distinct() : found.Union(VirtualTable.GetItemsOfRank(GameCards, rank)));
    }

    public List<CustomBoss> GetOwnBosses() => Plan.stages.Select(stage => stage.boss).Concat(Plan.Pictures.Where(picture => !picture.IsUploaded).SelectMany(picture => new[] { picture.figure, picture.scene }))
        .Distinct().Select(FindCustomBoss).Where(boss => boss != null).ToList();

    // The rank of the heroes before this stage.
    public int GetRank(int stage) => Mathf.Clamp(Plan.stages.Take(stage).Select(FindBoss).Where(boss => boss != null).Select(boss => boss.rank).Append(Plan.startRank).Max(), 0, HeroGroup.MaxRank);

    public Texture2D GetBanner(CampaignStage stage) => FindCustomBoss(stage.boss) is CustomBoss custom ? _sources.BossPictures.GetBanner(custom) : FindBoss(stage)?.banner;

    // The boss a picture means, or null. Without a stage the last boss stands for the campaign.
    public string ResolveBoss(string name, CampaignStage stage)
    {
        if (name != StoryPicture.StageBoss)
            return name;
        return stage != null ? stage.boss : Plan.stages.LastOrDefault(other => other.boss.Length > 0)?.boss ?? string.Empty;
    }

    public StoryImage GetImage(StoryPicture picture, CampaignStage stage, bool isWide)
    {
        if (picture.IsUploaded)
            return new StoryImage
            {
                Scene = _sources.StoryPictures.Cut(picture.upload.file, isWide ? picture.upload.wide : picture.upload.upright, isWide ? BossPictures.Wide : BossPictures.Upright)
            };
        StoryImage place = GetParts(ResolveBoss(picture.scene, stage), isWide, false);
        StoryImage who = picture.figure.Length == 0 ? default : GetParts(ResolveBoss(picture.figure, stage), isWide, true);
        return new StoryImage { Scene = who.Scene != null && who.Figure == null ? who.Scene : place.Scene, Figure = who.Figure };
    }

    public Texture2D GetOriginal(string file) => _sources.StoryPictures.GetOriginal(file);
    public Texture2D GetBossPicture(string file) => _sources.BossPictures.GetOriginal(file);

    // An uploaded picture of a boss is both in one, so it comes as the place.
    private StoryImage GetParts(string name, bool isWide, bool withFigure)
    {
        if (FindCustomBoss(name) is CustomBoss custom)
            return _sources.BossPictures.GetParts(custom, isWide, withFigure);
        BossData boss = FindBoss(name);
        return boss == null ? default : BossPictures.GetParts(boss, isWide);
    }

    // The originals are only needed for cutting.
    public void ReleaseOriginals()
    {
        _sources.BossPictures.Dispose();
        _sources.CardPictures.Dispose();
        _sources.StoryPictures.Dispose();
    }

    // For a campaign nobody looks at any longer. Never for one on this device, whose pictures
    // belong to the editors.
    public void DisposePictures()
    {
        _sources.BossPictures.DisposeAll();
        _sources.CardPictures.DisposeAll();
        _sources.StoryPictures.DisposeAll();
    }
}
