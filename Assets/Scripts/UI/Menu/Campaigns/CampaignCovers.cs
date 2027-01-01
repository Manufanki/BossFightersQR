using System;
using System.Collections.Generic;
using UnityEngine;

// The pictures of campaigns from the server. Most are made of parts this device has, the others are
// downloaded.
public sealed class CampaignCovers
{
    private readonly ICommunityService _service;
    private readonly Func<string, BossData> _findBoss;
    private readonly List<Texture2D> _own = new List<Texture2D>();

    public CampaignCovers(ICommunityService service, Func<string, BossData> findBoss)
    {
        _service = service;
        _findBoss = findBoss;
    }

    public BannerCard Create(CampaignEntry entry, Action onTap) => Create(entry.name, entry.template, entry.banner, onTap);

    public BannerCard Create(string title, string template, string file, Action onTap, string note = null)
    {
        BannerCard card = CampaignBanner.Create(title, Read(template), onTap, note);
        if (file.Length > 0)
            _service.DownloadPicture(file, bytes =>
            {
                // The list may be gone by now.
                if (card.panel == null)
                    return;
                Texture2D banner = BossPictures.Decode(bytes);
                if (banner == null)
                    return;
                _own.Add(banner);
                card.Picture.Clear();
                card.Picture.Add(new StoryPictureView(new StoryImage { Scene = banner }));
            });
        return card;
    }

    public StoryImage Read(string template)
    {
        StoryImage image = CampaignCover.Read(template, _findBoss, out bool isDrawn);
        if (isDrawn)
            _own.Add(image.Figure);
        return image;
    }

    public void Clear()
    {
        foreach (Texture2D picture in _own)
            UnityEngine.Object.Destroy(picture);
        _own.Clear();
    }
}
