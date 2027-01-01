using System;
using UnityEngine;

// Gives the cards of the players their picture: a part of an uploaded one, or a drawing of the game.
public sealed class CardPictures : IDisposable
{
    // The shape of the picture on every size of card.
    public static readonly Vector2Int Size = new Vector2Int(480, 360);

    private readonly PictureCache _cache;
    private readonly Func<string, CardData> _findTemplate;

    public CardPictures(CardStore store, Func<string, CardData> findTemplate) : this(store.ReadPicture, findTemplate) { }

    public CardPictures(Func<string, byte[]> readPicture, Func<string, CardData> findTemplate)
    {
        _cache = new PictureCache(readPicture);
        _findTemplate = findTemplate;
    }

    public void Apply(CustomCard card) => card.Data.picture = card.Picture.file.Length > 0
        ? _cache.Cut(card.Picture.file, card.Picture.wide, Size) : _findTemplate(card.Picture.template)?.picture;

    // Sharper than on the screen. Null if the card shows no uploaded picture; the caller destroys it.
    public Texture2D CreateForPrint(CustomCard card) => card.Picture.file.Length > 0 && GetOriginal(card.Picture.file) is Texture2D original
        ? BossPictures.Cut(original, card.Picture.wide, 2 * Size) : null;

    public Texture2D GetOriginal(string file) => _cache.GetOriginal(file);
    public void Dispose() => _cache.Dispose();

    // For cards nobody looks at any longer.
    public void DisposeAll() => _cache.DisposeAll();
}
