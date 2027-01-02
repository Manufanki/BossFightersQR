using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The cards the players made, as files on this device.
public sealed class CardStore
{
    private readonly FileShelf _shelf;
    private readonly List<CustomCard> _cards = new List<CustomCard>();

    // The last changed card comes first.
    public IEnumerable<CustomCard> Cards => _cards.OrderByDescending(card => card.Changed, StringComparer.Ordinal);
    public int Unreadable => _shelf.Unreadable;

    // Tests use their own folder.
    public CardStore(string folder = null)
    {
        _shelf = new FileShelf(folder ?? Path.Combine(Application.persistentDataPath, "Cards"));
        _shelf.ReadAll((id, text) =>
        {
            var card = new CustomCard(id, ScriptableObject.CreateInstance<CardData>());
            card.Read(text);
            _cards.Add(card);
        });
    }

    public CustomCard FindById(string id) => _cards.Find(card => card.Id == id);
    public CustomCard FindByName(string name) => _cards.Find(card => card.Data.name == name);
    public CustomCard Find(CardData data) => data == null ? null : _cards.Find(card => card.Data.name == data.name);

    // The card belongs to the players from now on, with its own file.
    public CustomCard Add(CardData data, BossPicture picture = null, bool hasOwnText = false)
    {
        var card = new CustomCard(Guid.NewGuid().ToString("N"), data) { Picture = picture ?? new BossPicture(), HasOwnText = hasOwnText };
        _cards.Add(card);
        Save(card);
        return card;
    }

    // A card from the server with its picture. Without an id it becomes a new card with a code of its
    // own, otherwise it stays the same card and replaces an earlier version.
    public CustomCard Add(CustomCard loaded, Func<string, byte[]> readPicture, string id = null)
    {
        var data = ScriptableObject.CreateInstance<CardData>();
        BossFormat.Read(BossFormat.Write(loaded.Data), data);
        if (id != null)
            return Replace(id, data, loaded, readPicture);
        CustomCard card = Add(data, loaded.Picture.WithFile(string.Empty), loaded.HasOwnText);
        if (loaded.Picture.file.Length > 0)
            card.Picture.file = AddPicture(card, readPicture(loaded.Picture.file) ?? Array.Empty<byte>());
        Save(card);
        return card;
    }

    private CustomCard Replace(string id, CardData data, CustomCard loaded, Func<string, byte[]> readPicture)
    {
        // First, because it may be the picture of the version that goes.
        byte[] jpeg = loaded.Picture.file.Length > 0 ? readPicture(loaded.Picture.file) : null;
        if (FindById(id) is CustomCard old)
            Delete(old);
        var card = new CustomCard(id, data) { HasOwnText = loaded.HasOwnText, Picture = loaded.Picture.WithFile(string.Empty) };
        card.TakeIdentity(loaded);
        if (jpeg != null)
        {
            card.Picture.file = AddPicture(card, jpeg);
            card.Online.files.Add(new OnlineFile { here = card.Picture.file, there = loaded.Picture.file });
        }
        card.Online.changed = card.Changed;
        _cards.Add(card);
        Write(card);
        return card;
    }

    // A copy of a card of the game or of an own one. Nobody can scan it.
    public static CardData Copy(CardData data)
    {
        var copy = ScriptableObject.CreateInstance<CardData>();
        BossFormat.Read(BossFormat.Write(data), copy);
        copy.cardName = Texts.Format($"{data.Title} (Kopie)");
        copy.description = data.Text;
        if (!data.IsMadeByPlayers)
            foreach (SpecialCardEffect special in copy.effects.OfType<SpecialCardEffect>().Where(special => !string.IsNullOrEmpty(special.description)))
                special.description = Texts.Get(special.description);
        copy.qrId = string.Empty;
        return copy;
    }

    public CustomCard Copy(CustomCard card)
    {
        CustomCard copy = Add(Copy(card.Data), JsonUtility.FromJson<BossPicture>(JsonUtility.ToJson(card.Picture)), card.HasOwnText);
        // Every card has its own files, so deleting one never takes the picture of the other.
        if (copy.Picture.file.Length > 0)
            copy.Picture.file = AddPicture(copy, ReadPicture(copy.Picture.file) ?? Array.Empty<byte>());
        Save(copy);
        return copy;
    }

    public void Save(CustomCard card)
    {
        card.MarkChanged();
        Write(card);
    }

    // Remembers what the server has now, or that it has nothing any more.
    public void SaveOnline(CustomCard card, string changed, List<OnlineFile> files)
    {
        card.Online.changed = changed;
        card.Online.files = files;
        // The card may have been deleted while it was on its way.
        if (_cards.Contains(card))
            Write(card);
    }

    public void ChangeCode(CustomCard card)
    {
        card.ChangeCode();
        if (_cards.Contains(card))
            Write(card);
    }

    private void Write(CustomCard card) => _shelf.Write(card.Id, card.Write());

    public void Delete(CustomCard card)
    {
        _cards.Remove(card);
        _shelf.Delete(card.Id);
    }

    public string AddPicture(CustomCard card, byte[] jpeg) => _shelf.AddPicture(card.Id, jpeg);
    public byte[] ReadPicture(string file) => _shelf.ReadPicture(file);
    public void Tidy(CustomCard card) => _shelf.Tidy(card.Id, new[] { card.Picture });
}
