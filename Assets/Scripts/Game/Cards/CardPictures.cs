using System;
using UnityEngine;

// Gives the cards of the players their picture: a part of an uploaded one, or a drawing of the game.
public sealed class CardPictures : IDisposable
{
    // The shape of the picture on every size of card.
    public static readonly Vector2Int Size = new Vector2Int(480, 360);

    private readonly PictureCache _cache;
    private readonly Func<string, CardData> _findTemplate;

    public CardPictures(CardStore store, Func<string, CardData> findTemplate)
    {
        _cache = new PictureCache(store.ReadPicture);
        _findTemplate = findTemplate;
    }

    public void Apply(CustomCard card) => card.Data.picture = card.Picture.file.Length > 0
        ? _cache.Cut(card.Picture.file, card.Picture.wide, Size) : _findTemplate(card.Picture.template)?.picture;

    public Texture2D GetOriginal(string file) => _cache.GetOriginal(file);
    public void Dispose() => _cache.Dispose();
}
