using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What the heroes take along to the quick game: items of the game, own ones and those of other
// players that are switched on in the library. This device remembers the choice.
public sealed class QuickItems
{
    public const string Key = "QuickGameItems";

    [Serializable]
    private class Saved
    {
        public bool isChosen;
        public List<string> items = new List<string>();
    }

    private readonly IReadOnlyList<CardData> _gameCards;
    private readonly CardStore _own;
    private readonly CardPictures _ownPictures;
    private readonly CardCollection _collection;
    private readonly CardPictures _libraryPictures;
    private readonly Saved _saved;

    public QuickItems(IReadOnlyList<CardData> gameCards, CardStore own, CardPictures ownPictures, CardCollection collection)
    {
        _gameCards = gameCards;
        _own = own;
        _ownPictures = ownPictures;
        _collection = collection;
        _libraryPictures = new CardPictures(collection.ReadPicture, name => gameCards.FirstOrDefault(card => card != null && card.name == name));
        _saved = JsonUtility.FromJson<Saved>(PlayerPrefs.GetString(Key, "{}")) ?? new Saved();
    }

    // Everything to choose from. The items of the game come first, unfinished ones are left out.
    public List<CardData> GetAll()
    {
        List<CardData> all = VirtualTable.Sort(_gameCards.Where(card => card != null && card.isItem));
        Add(_own.Cards, _ownPictures);
        Add(_collection.Taken, _libraryPictures);
        return all;

        void Add(IEnumerable<CustomCard> cards, CardPictures pictures)
        {
            // An own card may also be switched on in the library.
            foreach (CustomCard card in cards.Where(card => card.Data.isItem && CardCheck.Run(card.Data).Count == 0 && !all.Exists(other => other.qrId == card.Data.qrId)).ToList())
            {
                pictures.Apply(card);
                all.Add(card.Data);
            }
        }
    }

    // Until somebody chooses, the group has the items of its rank.
    public List<CardData> GetChosen(int rank)
    {
        List<CardData> all = GetAll();
        return _saved.isChosen ? all.Where(item => _saved.items.Contains(item.name)).ToList() : VirtualTable.GetItemsOfRank(_gameCards, rank).ToList();
    }

    // Returns whether the heroes take it along now.
    public bool Toggle(CardData item, int rank)
    {
        if (!_saved.isChosen)
        {
            _saved.items = GetChosen(rank).Select(chosen => chosen.name).ToList();
            _saved.isChosen = true;
        }
        bool isTaken = !_saved.items.Remove(item.name);
        if (isTaken)
            _saved.items.Add(item.name);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(_saved));
        PlayerPrefs.Save();
        return isTaken;
    }
}
