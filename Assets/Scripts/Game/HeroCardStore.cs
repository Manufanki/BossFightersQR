using System;
using System.Collections.Generic;
using UnityEngine;

// The QR codes of the hero and class cards. They are not part of the card data yet, so the
// players tell the app once which card they scanned, and it is remembered on the device.
public sealed class HeroCardStore
{
    [Serializable]
    private class Entry
    {
        public string qrId;
        public HeroType hero;
        public ClassType heroClass;
    }

    [Serializable]
    private class EntryList
    {
        public List<Entry> entries = new List<Entry>();
    }

    private readonly string _key;
    private readonly EntryList _list;

    // Tests use their own key so they never touch the cards of the players.
    public HeroCardStore(string key = "HeroCards")
    {
        _key = key;
        _list = JsonUtility.FromJson<EntryList>(PlayerPrefs.GetString(key, "{}")) ?? new EntryList();
    }

    // Exactly one of the two results differs from All if the code is known.
    public bool TryGet(string qrId, out HeroType hero, out ClassType heroClass)
    {
        Entry entry = _list.entries.Find(candidate => candidate.qrId == qrId);
        hero = entry?.hero ?? HeroType.All;
        heroClass = entry?.heroClass ?? ClassType.All;
        return entry != null;
    }

    public void Learn(string qrId, HeroType hero) => Store(new Entry { qrId = qrId, hero = hero });
    public void Learn(string qrId, ClassType heroClass) => Store(new Entry { qrId = qrId, heroClass = heroClass });

    private void Store(Entry entry)
    {
        // A card has one code, so a wrong answer is corrected by scanning the right card.
        _list.entries.RemoveAll(other => other.qrId == entry.qrId
            || (other.hero == entry.hero && other.heroClass == entry.heroClass));
        _list.entries.Add(entry);
        PlayerPrefs.SetString(_key, JsonUtility.ToJson(_list));
        PlayerPrefs.Save();
    }
}
