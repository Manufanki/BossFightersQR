using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Uploaded pictures as textures: the originals for cutting, and the parts the game shows.
public sealed class PictureCache : IDisposable
{
    private readonly Func<string, byte[]> _readPicture;
    private readonly Dictionary<string, Texture2D> _originals = new Dictionary<string, Texture2D>();
    private readonly Dictionary<string, Texture2D> _cuts = new Dictionary<string, Texture2D>();

    public PictureCache(Func<string, byte[]> readPicture) => _readPicture = readPicture;

    public Texture2D Cut(string file, PictureCut cut, Vector2Int size)
    {
        string key = FormattableString.Invariant($"{file} {size.x} {cut.x:F3} {cut.y:F3} {cut.zoom:F3}");
        if (_cuts.TryGetValue(key, out Texture2D known) && known != null)
            return known;
        Texture2D original = GetOriginal(file);
        if (original == null)
            return null;

        // While somebody moves a slider, every position makes a new picture. Only the last one is kept.
        string start = $"{file} {size.x} ";
        foreach (string old in _cuts.Keys.Where(other => other.StartsWith(start, StringComparison.Ordinal)).ToArray())
        {
            UnityEngine.Object.Destroy(_cuts[old]);
            _cuts.Remove(old);
        }
        return _cuts[key] = BossPictures.Cut(original, cut, size);
    }

    public Texture2D GetOriginal(string file)
    {
        if (_originals.TryGetValue(file, out Texture2D known) && known != null)
            return known;
        byte[] bytes = _readPicture(file);
        Texture2D texture = BossPictures.Decode(bytes);
        if (texture != null)
            _originals[file] = texture;
        return texture;
    }

    // The cut pictures stay, because the fight shows them. The originals are only needed for cutting.
    public void Dispose()
    {
        foreach (Texture2D texture in _originals.Values)
            UnityEngine.Object.Destroy(texture);
        _originals.Clear();
    }

    // For pictures nobody looks at any longer.
    public void DisposeAll()
    {
        Dispose();
        foreach (Texture2D texture in _cuts.Values)
            UnityEngine.Object.Destroy(texture);
        _cuts.Clear();
    }
}
