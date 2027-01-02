using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The campaigns the players made, as files on this device.
public sealed class CampaignStore
{
    private readonly FileShelf _shelf;
    private readonly List<CustomCampaign> _campaigns = new List<CustomCampaign>();

    // The last changed campaign comes first.
    public IEnumerable<CustomCampaign> Campaigns => _campaigns.OrderByDescending(campaign => campaign.Changed, StringComparer.Ordinal);
    public int Unreadable => _shelf.Unreadable;

    // Tests use their own folder.
    public CampaignStore(string folder = null)
    {
        _shelf = new FileShelf(folder ?? Path.Combine(Application.persistentDataPath, "Campaigns"));
        _shelf.ReadAll((id, text) =>
        {
            var campaign = new CustomCampaign(id);
            campaign.Read(text);
            _campaigns.Add(campaign);
        });
    }

    public CustomCampaign Find(string id) => _campaigns.Find(campaign => campaign.Id == id);

    // The campaigns that need this boss or card, by its asset name.
    public IEnumerable<CustomCampaign> FindUsers(string name) => _campaigns.Where(campaign =>
        campaign.Plan.stages.Any(stage => stage.boss == name) || campaign.Plan.CardNames.Contains(name) || campaign.Plan.Pictures.Any(picture => picture.figure == name));

    public CustomCampaign Add(CampaignPlan plan, string id = null)
    {
        var campaign = new CustomCampaign(id ?? Guid.NewGuid().ToString("N"), plan);
        _campaigns.Add(campaign);
        Save(campaign);
        return campaign;
    }

    // The copy uses the same bosses and cards, but it has its own pictures and its own stages.
    public CustomCampaign Copy(CustomCampaign campaign)
    {
        CampaignPlan plan = campaign.Plan.Copy();
        plan.title = Texts.Format($"{plan.title} (Kopie)");
        foreach (CampaignStage stage in plan.stages)
            stage.id = CampaignStage.Create().id;
        CustomCampaign copy = Add(plan);
        foreach (BossPicture picture in copy.Uploads)
            picture.file = AddPicture(copy, ReadPicture(picture.file) ?? Array.Empty<byte>());
        Save(copy);
        return copy;
    }

    // A campaign from the server becomes one of this device, and its bosses and cards move into their
    // workshops. With its id it stays the same campaign.
    public CustomCampaign Import(CampaignContent content, BossStore bosses, CardStore cards, string id = null)
    {
        CampaignPlan plan = content.Plan.Copy();
        var names = new Dictionary<string, string>();
        foreach (CustomBoss boss in content.GetOwnBosses())
            names[boss.Data.name] = bosses.Add(boss, content.ReadPicture).Data.name;
        foreach (CustomCard card in content.GetOwnCards())
            names[card.Data.name] = cards.Add(card, content.ReadPicture).Data.name;
        string Rename(string name) => names.TryGetValue(name, out string here) ? here : name;
        plan.startItems = plan.startItems.Select(Rename).ToList();
        foreach (CampaignStage stage in plan.stages)
        {
            stage.boss = Rename(stage.boss);
            stage.loot = stage.loot.Select(Rename).ToList();
        }
        foreach (StoryPicture picture in plan.Pictures)
        {
            picture.scene = Rename(picture.scene);
            picture.figure = Rename(picture.figure);
        }
        CustomCampaign campaign = Add(plan, id);
        foreach (BossPicture picture in campaign.Uploads)
            picture.file = AddPicture(campaign, content.ReadPicture(picture.file) ?? Array.Empty<byte>());
        Save(campaign);
        if (id != null)
            SaveOnline(campaign, campaign.Changed, new List<OnlineFile>());
        return campaign;
    }

    public void Save(CustomCampaign campaign)
    {
        campaign.MarkChanged();
        Write(campaign);
    }

    // Remembers what the server has now, or that it has nothing any more.
    public void SaveOnline(CustomCampaign campaign, string changed, List<OnlineFile> files)
    {
        campaign.Online.changed = changed;
        campaign.Online.files = files;
        // The campaign may have been deleted while it was on its way.
        if (_campaigns.Contains(campaign))
            Write(campaign);
    }

    private void Write(CustomCampaign campaign) => _shelf.Write(campaign.Id, campaign.Write());

    public void Delete(CustomCampaign campaign)
    {
        _campaigns.Remove(campaign);
        _shelf.Delete(campaign.Id);
    }

    public string AddPicture(CustomCampaign campaign, byte[] jpeg) => _shelf.AddPicture(campaign.Id, jpeg);
    public byte[] ReadPicture(string file) => _shelf.ReadPicture(file);
    public void Tidy(CustomCampaign campaign) => _shelf.Tidy(campaign.Id, campaign.Uploads);
}
