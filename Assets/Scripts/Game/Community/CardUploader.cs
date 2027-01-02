using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Brings a card to the server and takes it away again. The server gives every QR code to one card
// only; if somebody else has the code already, the card gets a new one.
public sealed class CardUploader
{
    // Codes are random, so even a second one is nearly impossible.
    public const int MostNewCodes = 5;

    private readonly ICommunityService _service;
    private readonly CardStore _store;

    public CardUploader(ICommunityService service, CardStore store)
    {
        _service = service;
        _store = store;
    }

    // Progress goes from 0 to 1. The answer is empty or an error. A card with a new code is added to
    // the list.
    public void Upload(CustomCard card, string author, List<CustomCard> renewed, Action<float> onProgress, Action<string> onDone)
    {
        string changed = card.Changed;
        string file = card.Picture.file;
        var files = new Dictionary<string, string>();
        OnlineFile known = card.Online.files.Find(other => other.here == file && other.there.StartsWith(_service.PersonId + "/", StringComparison.Ordinal));
        onProgress(0);
        if (file.Length == 0 || known != null)
        {
            if (known != null)
                files[file] = known.there;
            Publish();
            return;
        }

        byte[] jpeg = PictureSize.Fit(_store.ReadPicture(file));
        if (jpeg == null)
        {
            onDone("refused");
            return;
        }
        files[file] = $"{_service.PersonId}/{Guid.NewGuid():N}.jpg";
        _service.UploadPicture(files[file], jpeg, error =>
        {
            if (error.Length > 0)
                onDone(error);
            else
                Publish();
        });

        void Publish()
        {
            onProgress(0.5f);
            _service.PublishCard(new CardUpload
            {
                p_id = card.Id,
                p_author = author,
                p_name = card.Data.cardName,
                p_picture = files.Values.FirstOrDefault() ?? string.Empty,
                p_data = card.WriteForServer(files)
            }, Finish);
        }

        void Finish(CommunityReply reply)
        {
            if (reply.error == CommunityErrors.CodeTaken && renewed.Count < MostNewCodes)
            {
                _store.ChangeCode(card);
                renewed.Add(card);
                Publish();
                return;
            }
            if (reply.error.Length == 0)
                _store.SaveOnline(card, changed, files.Select(pair => new OnlineFile { here = pair.Key, there = pair.Value }).ToList());
            onDone(reply.error);
        }
    }

    public void Remove(string id, Action<string> onDone) => _service.RemoveCard(id, reply =>
    {
        bool isGone = reply.error.Length == 0 || reply.error == CommunityErrors.Unknown;
        if (isGone && _store.FindById(id.Replace("-", string.Empty)) is CustomCard card)
            _store.SaveOnline(card, string.Empty, new List<OnlineFile>());
        onDone(isGone ? string.Empty : reply.error);
    });

    // A card from the list of the server, still without its picture. Null if this version of the game
    // cannot use it.
    public static CustomCard Read(CardEntry entry)
    {
        var card = new CustomCard(entry.LocalId, ScriptableObject.CreateInstance<CardData>());
        try
        {
            card.Read(entry.data);
        }
        catch (Exception exception) when (exception is FormatException || exception is ArgumentException)
        {
            Debug.LogWarning($"[CardUploader] {entry.id} cannot be read: {exception.Message}");
            return null;
        }
        card.Author = entry.author;
        // Somebody may have uploaded it past the editor.
        return CardCheck.Run(card.Data).Count == 0 ? card : null;
    }
}
