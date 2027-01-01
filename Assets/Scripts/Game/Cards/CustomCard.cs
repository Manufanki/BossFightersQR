using System;
using System.Collections.Generic;
using System.Linq;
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
    }

    // Decks and moves refer to the name of a card, so it must not clash with a card of the game.
    private const string NamePrefix = "card-";
    private const int CodeBytes = 6;

    public string Id { get; }
    public CardData Data { get; }
    public string Changed { get; private set; } = string.Empty;
    // Otherwise the text follows the effects.
    public bool HasOwnText { get; set; }
    // Uploaded, or the drawing of a card of the game as its template. Cards only show the wide cut.
    public BossPicture Picture { get; set; } = new BossPicture();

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
    // which all end with "==", so the two never meet.
    public string Code => Convert.ToBase64String(Enumerable.Range(0, CodeBytes).Select(i => Convert.ToByte(Id.Substring(2 * i, 2), 16)).ToArray());

    public void MarkChanged() => Changed = DateTime.UtcNow.ToString("s");

    public string Write()
    {
        if (!HasOwnText)
            Data.description = CardWords.Describe(Data);
        return JsonUtility.ToJson(new Saved { changed = Changed, hasOwnText = HasOwnText, picture = Picture, card = BossFormat.Write(Data) });
    }

    // The same for the server, where the picture has another name.
    public string WriteForServer(IReadOnlyDictionary<string, string> files) => JsonUtility.ToJson(new Saved
    {
        changed = Changed, hasOwnText = HasOwnText, picture = Picture.WithFile(Picture.file.Length > 0 ? files[Picture.file] : string.Empty), card = BossFormat.Write(Data)
    });

    // Throws a FormatException or an ArgumentException if the text is broken.
    public void Read(string text)
    {
        Saved saved = JsonUtility.FromJson<Saved>(text) ?? throw new FormatException("This is no card.");
        BossFormat.Read(saved.card, Data);
        Data.qrId = Code;
        Changed = saved.changed;
        HasOwnText = saved.hasOwnText;
        Picture = saved.picture;
    }
}
