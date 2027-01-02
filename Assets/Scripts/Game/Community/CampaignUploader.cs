using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Brings a campaign to the server: first the pictures that are not there yet, then the campaign with
// its bosses and cards in one piece.
public sealed class CampaignUploader
{
    private readonly ICommunityService _service;
    private readonly CampaignStore _campaigns;
    private readonly BossStore _bosses;
    private readonly CardStore _cards;

    public CampaignUploader(ICommunityService service, CampaignStore campaigns, BossStore bosses, CardStore cards)
    {
        _service = service;
        _campaigns = campaigns;
        _bosses = bosses;
        _cards = cards;
    }

    // Progress goes from 0 to 1. The answer is empty or an error. Cards whose QR code was taken get a new
    // one and are added to the list.
    public void Upload(CustomCampaign campaign, CampaignContent content, string author, List<CustomCard> renewed, Action<float> onProgress, Action<string> onDone)
    {
        string changed = campaign.Changed;
        Dictionary<string, string> known = campaign.Online.files.ToDictionary(file => file.here, file => file.there);
        var files = new Dictionary<string, string>();
        var waiting = new Queue<(string Path, Func<byte[]> Read)>();
        foreach ((string file, Func<byte[]> read) in CampaignBundle.GetFiles(content, _campaigns, _bosses, _cards))
        {
            if (known.TryGetValue(file, out string there) && there.StartsWith(_service.PersonId + "/", StringComparison.Ordinal))
            {
                files[file] = there;
                continue;
            }
            files[file] = CreatePath();
            waiting.Enqueue((files[file], () => PictureSize.Fit(read())));
        }

        (string template, Texture2D picture, PictureCut cut) = CampaignCover.Describe(content);
        string banner = string.Empty;
        if (picture != null)
        {
            banner = CreatePath();
            byte[] jpeg = PictureSize.CreateBanner(picture, cut);
            waiting.Enqueue((banner, () => jpeg));
        }

        var upload = new CampaignUpload
        {
            p_id = campaign.Id,
            p_author = author,
            p_name = content.Plan.title,
            p_description = content.Plan.description,
            p_rank = content.FindBoss(content.Plan.stages[content.Plan.stages.Count - 1]).rank,
            p_stages = content.Plan.stages.Count,
            p_banner = banner,
            p_template = template,
            p_pictures = files.Values.ToList(),
            p_data = CampaignBundle.Write(content, files)
        };
        int all = waiting.Count + 1;
        Next();

        void Next()
        {
            onProgress(1 - (waiting.Count + 1f) / all);
            if (waiting.Count == 0)
            {
                _service.PublishCampaign(upload, Finish);
                return;
            }
            (string path, Func<byte[]> read) = waiting.Dequeue();
            byte[] jpeg = read();
            if (jpeg == null)
            {
                onDone("refused");
                return;
            }
            _service.UploadPicture(path, jpeg, error =>
            {
                if (error.Length > 0)
                    onDone(error);
                else
                    Next();
            });
        }

        void Finish(CommunityReply reply)
        {
            if (reply.error == CommunityErrors.CodeTaken && renewed.Count < CardUploader.MostNewCodes && content.GetOwnCards().Find(card => card.Code == reply.taken) is CustomCard twin)
            {
                _cards.ChangeCode(twin);
                renewed.Add(twin);
                upload.p_data = CampaignBundle.Write(content, files);
                _service.PublishCampaign(upload, Finish);
                return;
            }
            if (reply.error.Length == 0)
                _campaigns.SaveOnline(campaign, changed, files.Select(file => new OnlineFile { here = file.Key, there = file.Value }).ToList());
            onDone(reply.error);
        }
    }

    public void Remove(CampaignEntry entry, Action<string> onDone) => _service.RemoveCampaign(entry.id, reply =>
    {
        bool isGone = reply.error.Length == 0 || reply.error == CommunityErrors.Unknown;
        CustomCampaign campaign = _campaigns.Find(entry.LocalId);
        if (isGone && campaign != null)
            _campaigns.SaveOnline(campaign, string.Empty, new List<OnlineFile>());
        onDone(isGone ? string.Empty : reply.error);
    });

    private string CreatePath() => $"{_service.PersonId}/{Guid.NewGuid():N}.jpg";
}
