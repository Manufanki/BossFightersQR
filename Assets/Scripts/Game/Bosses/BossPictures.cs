using System;
using System.Collections.Generic;
using UnityEngine;

// Turns the saved pictures of the players' bosses into the textures menu and fight show. Each
// picture is cut twice: upright for the fight and the boss information, wide for the lists.
public sealed class BossPictures : IDisposable
{
    public static readonly Vector2Int Upright = new Vector2Int(800, 1600);
    public static readonly Vector2Int Wide = new Vector2Int(1000, 400);

    private readonly PictureCache _cache;
    private readonly Func<string, BossData> _findTemplate;
    // Pictures of monsters by boss and place, with the monster they show.
    private readonly Dictionary<string, (string Code, Texture2D Picture)> _drawn = new Dictionary<string, (string, Texture2D)>();

    public BossPictures(BossStore store, Func<string, BossData> findTemplate) : this(store.ReadPicture, findTemplate) { }

    public BossPictures(Func<string, byte[]> readPicture, Func<string, BossData> findTemplate)
    {
        _cache = new PictureCache(readPicture);
        _findTemplate = findTemplate;
    }

    // For lists, which only show the wide picture.
    public Texture2D GetBanner(CustomBoss boss)
    {
        BossPicture picture = boss.FindPicture(string.Empty);
        if (picture == null)
            return null;
        if (picture.file.Length > 0)
            return Cut(picture.file, picture.wide, Wide);
        MonsterLook monster = MonsterLook.Read(picture.monster);
        return monster != null ? DrawBanner(boss, monster) : _findTemplate(picture.template)?.banner;
    }

    // The landscapes of the monsters are those of the bosses of the game.
    public BossData GetScene(MonsterLook monster) => _findTemplate(MonsterLook.Scenes[monster.Scene]);

    // Gives the boss and its states their textures.
    public void Apply(CustomBoss boss)
    {
        BossPicture picture = boss.FindPicture(string.Empty);
        BossData data = boss.Data;
        data.fightFigure = data.bannerFigure = data.bannerBackdrop = null;
        MonsterLook monster = MonsterLook.Read(picture?.monster);
        if (picture != null && picture.file.Length > 0)
        {
            data.fightPicture = data.backdrop = Cut(picture.file, picture.upright, Upright);
            data.banner = Cut(picture.file, picture.wide, Wide);
        }
        else if (monster != null)
        {
            BossData scene = GetScene(monster);
            data.fightPicture = DrawFight(boss, string.Empty, monster);
            data.backdrop = scene?.backdrop;
            data.banner = DrawBanner(boss, monster);
            data.fightFigure = Draw(boss, "figure", monster, () => MonsterPainter.DrawUpright(monster, null));
            data.bannerFigure = Draw(boss, "figure-wide", monster, () => MonsterPainter.DrawWide(monster, null));
            data.bannerBackdrop = scene?.bannerBackdrop;
        }
        else
        {
            BossData template = picture != null ? _findTemplate(picture.template) : null;
            data.fightPicture = template?.fightPicture;
            data.backdrop = template?.backdrop;
            data.banner = template?.banner;
            // Only drawn bosses can fall out of their picture.
            data.fightFigure = template?.fightFigure;
            data.bannerFigure = template?.bannerFigure;
            data.bannerBackdrop = template?.bannerBackdrop;
        }

        foreach (BossFormData form in data.forms)
        {
            BossPicture own = string.IsNullOrEmpty(form.name) ? null : boss.FindPicture(form.name);
            MonsterLook other = MonsterLook.Read(own?.monster);
            bool isUploaded = own != null && own.file.Length > 0;
            form.fightPicture = isUploaded ? Cut(own.file, own.upright, Upright) : other != null ? DrawFight(boss, form.name, other) : null;
            form.banner = isUploaded ? Cut(own.file, own.wide, Wide) : other != null ? DrawBanner(boss, other, form.name) : null;
        }
    }

    // The boss alone and its place, for stories. An uploaded picture is both in one and comes as the place.
    public StoryImage GetParts(CustomBoss boss, bool isWide, bool withFigure)
    {
        BossPicture picture = boss.FindPicture(string.Empty);
        if (picture == null)
            return default;
        if (picture.file.Length > 0)
            return new StoryImage { Scene = isWide ? Cut(picture.file, picture.wide, Wide) : Cut(picture.file, picture.upright, Upright) };
        MonsterLook monster = MonsterLook.Read(picture.monster);
        if (monster == null)
            return _findTemplate(picture.template) is BossData template ? GetParts(template, isWide) : default;
        StoryImage parts = GetScene(monster) is BossData scene ? GetParts(scene, isWide) : default;
        parts.Figure = !withFigure ? null : isWide ? Draw(boss, "figure-wide", monster, () => MonsterPainter.DrawWide(monster, null)) : Draw(boss, "figure", monster, () => MonsterPainter.DrawUpright(monster, null));
        return parts;
    }

    public static StoryImage GetParts(BossData boss, bool isWide)
    {
        bool isSplit = isWide ? boss.bannerFigure != null && boss.bannerBackdrop != null : boss.fightFigure != null && boss.backdrop != null;
        if (!isSplit)
            return new StoryImage { Scene = isWide ? boss.banner : boss.fightPicture != null ? boss.fightPicture : boss.backdrop };
        return isWide ? new StoryImage { Scene = boss.bannerBackdrop, Figure = boss.bannerFigure } : new StoryImage { Scene = boss.backdrop, Figure = boss.fightFigure };
    }

    private Texture2D DrawFight(CustomBoss boss, string form, MonsterLook monster) =>
        Draw(boss, "fight " + form, monster, () => MonsterPainter.DrawUpright(monster, GetScene(monster)?.backdrop));

    private Texture2D DrawBanner(CustomBoss boss, MonsterLook monster, string form = "") =>
        Draw(boss, "banner " + form, monster, () => MonsterPainter.DrawWide(monster, GetScene(monster)?.bannerBackdrop));

    // Every picture of a boss is drawn once. Another monster in the same place replaces it.
    private Texture2D Draw(CustomBoss boss, string place, MonsterLook monster, Func<Texture2D> draw)
    {
        string key = $"{boss.Id} {place}";
        string code = monster.Write();
        if (_drawn.TryGetValue(key, out (string Code, Texture2D Picture) known) && known.Picture != null)
        {
            if (known.Code == code)
                return known.Picture;
            UnityEngine.Object.Destroy(known.Picture);
        }
        Texture2D picture = draw();
        _drawn[key] = (code, picture);
        return picture;
    }

    private Texture2D Cut(string file, PictureCut cut, Vector2Int size) => _cache.Cut(file, cut, size);
    public Texture2D GetOriginal(string file) => _cache.GetOriginal(file);

    public static Texture2D Cut(Texture2D original, PictureCut cut, Vector2Int size, bool isReadable = false)
    {
        Rect part = GetPart(new Vector2(original.width, original.height), cut, (float)size.x / size.y);
        RenderTexture target = RenderTexture.GetTemporary(size.x, size.y, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture before = RenderTexture.active;
        Graphics.Blit(original, target, part.size, part.position);
        RenderTexture.active = target;
        var result = new Texture2D(size.x, size.y, TextureFormat.RGB24, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
        result.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
        result.Apply(false, !isReadable);
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(target);
        return result;
    }

    // The visible part as shares of the picture, measured from the lower left corner.
    public static Rect GetPart(Vector2 picture, PictureCut cut, float aspect)
    {
        float width = Mathf.Min(1, picture.y * aspect / picture.x);
        float height = Mathf.Min(1, picture.x / aspect / picture.y);
        float zoom = Mathf.Max(1, cut.zoom);
        var size = new Vector2(width / zoom, height / zoom);
        return new Rect((1 - size.x) * Mathf.Clamp01(cut.x), (1 - size.y) * (1 - Mathf.Clamp01(cut.y)), size.x, size.y);
    }

    // Null if this is no picture.
    public static Texture2D Decode(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0)
            return null;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        if (texture.LoadImage(bytes, false))
            return texture;
        UnityEngine.Object.Destroy(texture);
        return null;
    }

    // The cut pictures stay, because the fight shows them.
    public void Dispose() => _cache.Dispose();

    // For bosses nobody looks at any longer.
    public void DisposeAll()
    {
        _cache.DisposeAll();
        foreach ((string Code, Texture2D Picture) drawn in _drawn.Values)
            UnityEngine.Object.Destroy(drawn.Picture);
        _drawn.Clear();
    }
}
