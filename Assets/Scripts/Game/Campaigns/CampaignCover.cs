using System;
using System.Linq;
using UnityEngine;

// The picture of a campaign as a short text for lists: the place, then the boss of the game or the
// monster from the kit in front of it. Only uploaded pictures need a file.
public static class CampaignCover
{
    private const char Separator = '|';

    public static (string Template, Texture2D Picture, PictureCut Cut) Describe(CampaignContent content)
    {
        StoryPicture cover = content.Plan.cover;
        if (cover.IsUploaded)
            return (string.Empty, content.GetOriginal(cover.upload.file), cover.upload.wide);

        string figure = cover.figure.Length == 0 ? string.Empty : content.ResolveBoss(cover.figure, null);
        string scene = content.ResolveBoss(cover.scene, null);
        foreach (string name in new[] { figure, scene })
            if (content.FindCustomBoss(name)?.FindPicture(string.Empty) is BossPicture picture && picture.file.Length > 0)
                return (string.Empty, content.GetBossPicture(picture.file), picture.wide);
        return (GetScene(content, scene) + Separator + GetFigure(content, figure), null, null);
    }

    private static string GetFigure(CampaignContent content, string name)
    {
        BossPicture picture = content.FindCustomBoss(name)?.FindPicture(string.Empty);
        return picture == null ? content.FindCustomBoss(name) != null ? string.Empty : name : picture.monster.Length > 0 ? picture.monster : picture.template;
    }

    private static string GetScene(CampaignContent content, string name)
    {
        string figure = GetFigure(content, name);
        return MonsterLook.Read(figure) is MonsterLook look ? MonsterLook.Scenes[look.Scene] : figure;
    }

    // The picture of a monster is drawn for this list, so the caller destroys it.
    public static StoryImage Read(string template, Func<string, BossData> findBoss, out bool isDrawn)
    {
        isDrawn = false;
        string[] parts = (template ?? string.Empty).Split(Separator);
        var image = new StoryImage();
        if (findBoss(parts[0]) is BossData scene)
            image.Scene = BossPictures.GetParts(scene, true).Scene;
        string figure = parts.ElementAtOrDefault(1) ?? string.Empty;
        if (MonsterLook.Read(figure) is MonsterLook monster)
        {
            image.Figure = MonsterPainter.DrawWide(monster, null);
            isDrawn = true;
        }
        else if (findBoss(figure) is BossData boss)
        {
            StoryImage who = BossPictures.GetParts(boss, true);
            if (who.Figure == null)
                return who;
            image.Figure = who.Figure;
        }
        return image;
    }
}
