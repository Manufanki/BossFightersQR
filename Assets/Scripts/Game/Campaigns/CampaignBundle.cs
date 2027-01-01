using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A campaign as the server keeps it: the plan and every own boss and card it needs.
[Serializable]
public class CampaignBundle
{
    [Serializable]
    public class Part
    {
        public string id = string.Empty;
        public string data = string.Empty;
    }

    public int version = Version;
    public CampaignPlan plan = new CampaignPlan();
    public List<Part> bosses = new List<Part>();
    public List<Part> cards = new List<Part>();

    public const int Version = 1;

    // The pictures have other names on the server.
    public static string Write(CampaignContent content, IReadOnlyDictionary<string, string> files)
    {
        CampaignPlan plan = content.Plan.Copy();
        foreach (StoryPicture picture in plan.Pictures)
            picture.upload = picture.IsUploaded ? picture.upload.WithFile(files[picture.upload.file]) : new BossPicture();
        return JsonUtility.ToJson(new CampaignBundle
        {
            plan = plan,
            bosses = content.GetOwnBosses().Select(boss => new Part { id = boss.Id, data = boss.WriteForServer(files) }).ToList(),
            cards = content.GetOwnCards().Select(card => new Part { id = card.Id, data = card.WriteForServer(files) }).ToList()
        });
    }

    // Every uploaded picture the campaign shows, with the store that has it.
    public static List<(string File, Func<byte[]> Read)> GetFiles(CampaignContent content, CampaignStore campaigns, BossStore bosses, CardStore cards)
    {
        IEnumerable<(string, Func<byte[]>)> story = content.Plan.Pictures.Where(picture => picture.IsUploaded).Select(picture => (picture.upload.file, (Func<byte[]>)(() => campaigns.ReadPicture(picture.upload.file))));
        IEnumerable<(string, Func<byte[]>)> boss = content.GetOwnBosses().SelectMany(own => own.UsedPictures).Where(picture => picture.file.Length > 0).Select(picture => (picture.file, (Func<byte[]>)(() => bosses.ReadPicture(picture.file))));
        IEnumerable<(string, Func<byte[]>)> card = content.GetOwnCards().Where(own => own.Picture.file.Length > 0).Select(own => (own.Picture.file, (Func<byte[]>)(() => cards.ReadPicture(own.Picture.file))));
        return story.Concat(boss).Concat(card).GroupBy(file => file.Item1).Select(group => group.First()).ToList();
    }

    // Throws a FormatException or an ArgumentException if the text is broken.
    public static CampaignBundle Read(string text)
    {
        CampaignBundle bundle = JsonUtility.FromJson<CampaignBundle>(text) ?? throw new FormatException("This is no campaign.");
        if (bundle.version > Version)
            throw new FormatException("This needs a newer version of the game.");
        return bundle;
    }
}
