using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A campaign made by the players, with everything the editor needs to go on working on it.
public sealed class CustomCampaign
{
    [Serializable]
    private class Saved
    {
        public int version = Version;
        public string changed = string.Empty;
        public CampaignPlan plan = new CampaignPlan();
        public OnlineCopy online = new OnlineCopy();
    }

    private const int Version = 1;

    public string Id { get; }
    public CampaignPlan Plan { get; private set; }
    public string Changed { get; private set; } = string.Empty;
    // What the server has of this campaign.
    public OnlineCopy Online { get; private set; } = new OnlineCopy();

    public CustomCampaign(string id, CampaignPlan plan = null)
    {
        Id = id;
        Plan = plan ?? new CampaignPlan();
    }

    // All files of uploaded pictures.
    public IEnumerable<BossPicture> Uploads => Plan.Pictures.Where(picture => picture.IsUploaded).Select(picture => picture.upload);

    public void MarkChanged() => Changed = DateTime.UtcNow.ToString("s");

    public string Write() => JsonUtility.ToJson(new Saved { changed = Changed, plan = Plan, online = Online });

    // Throws a FormatException or an ArgumentException if the text is broken.
    public void Read(string text)
    {
        Saved saved = JsonUtility.FromJson<Saved>(text) ?? throw new FormatException("This is no campaign.");
        if (saved.version > Version)
            throw new FormatException("This needs a newer version of the game.");
        Plan = saved.plan;
        Changed = saved.changed;
        Online = saved.online;
    }

    // Undoing a change does not undo an upload.
    public void ReadEarlier(string text)
    {
        OnlineCopy online = Online;
        Read(text);
        Online = online;
    }
}
