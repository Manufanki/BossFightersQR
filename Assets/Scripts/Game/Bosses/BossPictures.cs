using System;
using UnityEngine;

// Turns the saved pictures of the players' bosses into the textures menu and fight show. Each
// picture is cut twice: upright for the fight and the boss information, wide for the lists.
public sealed class BossPictures : IDisposable
{
    public static readonly Vector2Int Upright = new Vector2Int(800, 1600);
    public static readonly Vector2Int Wide = new Vector2Int(1000, 400);

    private readonly PictureCache _cache;
    private readonly Func<string, BossData> _findTemplate;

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
        return picture.file.Length > 0 ? Cut(picture.file, picture.wide, Wide) : _findTemplate(picture.template)?.banner;
    }

    // Gives the boss and its states their textures.
    public void Apply(CustomBoss boss)
    {
        BossPicture picture = boss.FindPicture(string.Empty);
        bool isUploaded = picture != null && picture.file.Length > 0;
        BossData template = picture != null && !isUploaded ? _findTemplate(picture.template) : null;
        BossData data = boss.Data;
        data.fightPicture = isUploaded ? Cut(picture.file, picture.upright, Upright) : template?.fightPicture;
        data.backdrop = isUploaded ? data.fightPicture : template?.backdrop;
        data.banner = isUploaded ? Cut(picture.file, picture.wide, Wide) : template?.banner;
        // Only drawn bosses can fall out of their picture.
        data.fightFigure = template?.fightFigure;
        data.bannerFigure = template?.bannerFigure;
        data.bannerBackdrop = template?.bannerBackdrop;
        foreach (BossFormData form in data.forms)
        {
            BossPicture own = string.IsNullOrEmpty(form.name) ? null : boss.FindPicture(form.name);
            form.fightPicture = own != null && own.file.Length > 0 ? Cut(own.file, own.upright, Upright) : null;
            form.banner = own != null && own.file.Length > 0 ? Cut(own.file, own.wide, Wide) : null;
        }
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
    public void DisposeAll() => _cache.DisposeAll();
}
