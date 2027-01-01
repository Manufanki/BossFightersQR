using System;
using System.Collections.Generic;
using UnityEngine;

// Pictures for online bosses that need no download: a boss of the game or a monster from the kit.
public sealed class CommunityBanners
{
    private readonly BossPictures _pictures;
    private readonly Func<string, BossData> _findTemplate;
    private readonly List<Texture2D> _drawn = new List<Texture2D>();

    public CommunityBanners(BossPictures pictures, Func<string, BossData> findTemplate)
    {
        _pictures = pictures;
        _findTemplate = findTemplate;
    }

    public Texture2D GetBanner(CommunityEntry entry)
    {
        MonsterLook monster = MonsterLook.Read(entry.template);
        if (monster == null)
            return _findTemplate(entry.template)?.banner;
        Texture2D banner = MonsterPainter.DrawWide(monster, _pictures.GetScene(monster)?.bannerBackdrop);
        _drawn.Add(banner);
        return banner;
    }

    public void Clear()
    {
        foreach (Texture2D banner in _drawn)
            UnityEngine.Object.Destroy(banner);
        _drawn.Clear();
    }
}
