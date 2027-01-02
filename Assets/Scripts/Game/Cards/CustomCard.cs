using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

// A card made by the players, with everything the editor needs to go on working on it.
public sealed class CustomCard
{
    [Serializable]
    private class Saved
    {
        public string changed = string.Empty;
        public bool hasOwnText;
        public BossPicture picture = new BossPicture();
        public string card = string.Empty;
        // Empty if the code follows from the id.
        public string code = string.Empty;
        public string author = string.Empty;
        public OnlineCopy online = new OnlineCopy();
    }

    // Decks and moves refer to the name of a card, so it must not clash with a card of the game.
    private const string NamePrefix = "card-";
    private const int CodeBytes = 6;
    private static readonly Regex CodeForm = new Regex("^[A-Za-z0-9+/]{8}$");

    private string _ownCode = string.Empty;

    public string Id { get; }
    public CardData Data { get; }
    public string Changed { get; private set; } = string.Empty;
    // Otherwise the text follows the effects.
    public bool HasOwnText { get; set; }
    // Uploaded, or the drawing of a card of the game as its template. Cards only show the wide cut.
    public BossPicture Picture { get; set; } = new BossPicture();
    // Who made it. Empty for cards of this device.
    public string Author { get; set; } = string.Empty;
    // What the server has of this card.
    public OnlineCopy Online { get; private set; } = new OnlineCopy();

    public CustomCard(string id, CardData data)
    {
        Id = id;
        Data = data;
        data.name = NamePrefix + id;
        data.qrId = Code;
        data.IsMadeByPlayers = true;
        // The fight is another scene.
        data.hideFlags = HideFlags.DontUnloadUnusedAsset;
    }

    // The QR code of the printed card, always the same for the same card. As long as those of the game,
    // which all end with "==", so the two never meet. community.code_of on the server does the same.
    public string Code => _ownCode.Length > 0 ? _ownCode : Convert.ToBase64String(Enumerable.Range(0, CodeBytes).Select(i => Convert.ToByte(Id.Substring(2 * i, 2), 16)).ToArray());

    // Only for a card whose code belongs to another one on the server. Printed copies are worthless then.
    public void ChangeCode()
    {
        _ownCode = Convert.ToBase64String(Guid.NewGuid().ToByteArray().Take(CodeBytes).ToArray());
        Data.qrId = Code;
    }

    // It is the same card on another device.
    public void TakeIdentity(CustomCard other)
    {
        _ownCode = other.Code;
        Data.qrId = Code;
        Changed = other.Changed;
        Author = other.Author;
    }

    public void MarkChanged() => Changed = DateTime.UtcNow.ToString("s");

    public string Write()
    {
        if (!HasOwnText)
            Data.description = CardWords.Describe(Data);
        return JsonUtility.ToJson(new Saved { changed = Changed, hasOwnText = HasOwnText, picture = Picture, card = BossFormat.Write(Data), code = _ownCode, author = Author, online = Online });
    }

    // The same for the server, where the picture has another name.
    public string WriteForServer(IReadOnlyDictionary<string, string> files) => JsonUtility.ToJson(new Saved
    {
        changed = Changed, hasOwnText = HasOwnText, picture = Picture.WithFile(Picture.file.Length > 0 ? files[Picture.file] : string.Empty), card = BossFormat.Write(Data), code = Code
    });

    // Throws a FormatException or an ArgumentException if the text is broken.
    public void Read(string text)
    {
        Saved saved = JsonUtility.FromJson<Saved>(text) ?? throw new FormatException("This is no card.");
        if (saved.code.Length > 0 && !CodeForm.IsMatch(saved.code))
            throw new FormatException("This is no code of a card.");
        BossFormat.Read(saved.card, Data);
        _ownCode = saved.code;
        Data.qrId = Code;
        Changed = saved.changed;
        HasOwnText = saved.hasOwnText;
        Picture = saved.picture;
        Author = saved.author;
        Online = saved.online;
    }

    // Undoing a change does not undo an upload.
    public void ReadEarlier(string text)
    {
        OnlineCopy online = Online;
        string code = _ownCode;
        Read(text);
        Online = online;
        _ownCode = code;
        Data.qrId = Code;
    }
}
