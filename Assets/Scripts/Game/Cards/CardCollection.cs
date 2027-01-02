using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The printed cards the players own: those of the game except for the ones they switched off, and
// the cards of other players they switched on. Only these can be shown to the camera.
public sealed class CardCollection
{
    public const string Key = "MissingCards";

    [Serializable]
    private class Saved
    {
        public List<string> missing = new List<string>();
    }

    private readonly string _key;
    private readonly HashSet<string> _missing;
    private readonly CardStore _taken;

    // The cards of other players that are switched on. They are saved here, so a fight needs no server.
    public IEnumerable<CustomCard> Taken => _taken.Cards;

    // Tests use their own folder and key.
    public CardCollection(string folder = null, string key = Key)
    {
        _key = key;
        _missing = new HashSet<string>(JsonUtility.FromJson<Saved>(PlayerPrefs.GetString(key, "{}")).missing);
        _taken = new CardStore(folder ?? Path.Combine(Application.persistentDataPath, "CardLibrary"));
    }

    // About a card of the game. At first the players own all of them.
    public bool Owns(CardData card) => !_missing.Contains(card.name);

    public void SetOwned(IEnumerable<CardData> cards, bool isOwned)
    {
        foreach (CardData card in cards)
            if (isOwned)
                _missing.Remove(card.name);
            else
                _missing.Add(card.name);
        PlayerPrefs.SetString(_key, JsonUtility.ToJson(new Saved { missing = _missing.OrderBy(name => name, StringComparer.Ordinal).ToList() }));
        // Browsers may close the page at any time.
        PlayerPrefs.Save();
    }

    public CustomCard FindTaken(string id) => _taken.FindById(id);

    // Replaces an earlier version of the card.
    public CustomCard Take(CustomCard card, Func<string, byte[]> readPicture) => _taken.Add(card, readPicture, card.Id);

    public void Drop(string id)
    {
        if (FindTaken(id) is CustomCard card)
            _taken.Delete(card);
    }

    public byte[] ReadPicture(string file) => _taken.ReadPicture(file);

    public List<CardData> GetMissing(IEnumerable<CardData> cards) => cards.Where(card => card != null && !Owns(card)).ToList();

    // Own cards of a campaign may be among those of other players as well.
    public List<CardData> GetPlayable(IEnumerable<CardData> cards)
    {
        List<CardData> owned = cards.Where(card => card != null && Owns(card)).ToList();
        var codes = new HashSet<string>(owned.Select(card => card.qrId));
        return owned.Concat(Taken.Select(card => card.Data).Where(card => !codes.Contains(card.qrId))).ToList();
    }
}
