using System;
using UnityEngine;

// Makes pictures small enough for the server, which refuses everything above 300 KB.
public static class PictureSize
{
    public const int MostBytes = 290 * 1024;
    // The picture in the list of all bosses.
    public static readonly Vector2Int Banner = new Vector2Int(500, 200);

    private const int BannerQuality = 75;
    private const float Step = 0.8f;
    private static readonly int[] Qualities = { 82, 68 };

    // Null if this is no picture.
    public static byte[] Fit(byte[] bytes, int mostBytes = MostBytes)
    {
        bool isJpeg = bytes != null && bytes.Length > 2 && bytes[0] == 0xFF && bytes[1] == 0xD8;
        if (isJpeg && bytes.Length <= mostBytes)
            return bytes;
        Texture2D original = BossPictures.Decode(bytes);
        if (original == null)
            return null;
        try
        {
            for (float scale = 1; ; scale *= Step)
            {
                var size = new Vector2Int(Math.Max(1, Mathf.RoundToInt(original.width * scale)), Math.Max(1, Mathf.RoundToInt(original.height * scale)));
                Texture2D smaller = BossPictures.Cut(original, new PictureCut(), size, true);
                foreach (int quality in Qualities)
                {
                    byte[] jpeg = smaller.EncodeToJPG(quality);
                    if (jpeg.Length > mostBytes && size.x > 1)
                        continue;
                    UnityEngine.Object.Destroy(smaller);
                    return jpeg;
                }
                UnityEngine.Object.Destroy(smaller);
            }
        }
        finally
        {
            UnityEngine.Object.Destroy(original);
        }
    }

    public static byte[] CreateBanner(Texture2D original, PictureCut cut)
    {
        Texture2D banner = BossPictures.Cut(original, cut, Banner, true);
        byte[] jpeg = banner.EncodeToJPG(BannerQuality);
        UnityEngine.Object.Destroy(banner);
        return jpeg;
    }
}
