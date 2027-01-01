using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// All groups on this device. In the web version PlayerPrefs are stored by the browser.
public sealed class GroupStore
{
    [Serializable]
    private class GroupList
    {
        public List<HeroGroup> groups = new List<HeroGroup>();
        public string activeId = string.Empty;
    }

    private readonly string _key;
    private readonly GroupList _list;

    public IReadOnlyList<HeroGroup> Groups => _list.groups;

    // The group that plays next. Null only if there is no group.
    public HeroGroup Active => Find(_list.activeId) ?? _list.groups.FirstOrDefault();

    // Tests use their own key so they never touch the groups of the players.
    public GroupStore(string key = "Groups")
    {
        _key = key;
        _list = JsonUtility.FromJson<GroupList>(PlayerPrefs.GetString(key, "{}")) ?? new GroupList();
    }

    // The new group is the active one.
    public HeroGroup Create()
    {
        var group = new HeroGroup { id = Guid.NewGuid().ToString("N"), name = FindFreeName() };
        _list.groups.Add(group);
        Activate(group);
        return group;
    }

    // The group of an online lobby, so everybody finds their way back later.
    public void Mirror(HeroGroup online, string lobbyCode)
    {
        HeroGroup group = Find(online.id);
        if (group == null)
            _list.groups.Add(group = new HeroGroup { id = online.id });
        group.name = online.name;
        group.rank = online.rank;
        group.victories = online.victories;
        group.members = online.members.Select(member => member.Copy()).ToList();
        group.lobbyCode = lobbyCode;
        Activate(group);
    }

    public void Activate(HeroGroup group)
    {
        _list.activeId = group.id;
        Save();
    }

    public void Delete(HeroGroup group)
    {
        _list.groups.Remove(group);
        Save();
    }

    public HeroGroup Find(string id) => _list.groups.Find(group => group.id == id);

    // Call after every change of a group. Browsers may close the page at any time.
    public void Save()
    {
        PlayerPrefs.SetString(_key, JsonUtility.ToJson(_list));
        PlayerPrefs.Save();
    }

    private string FindFreeName()
    {
        int number = 1;
        while (_list.groups.Exists(group => group.name == Texts.Format($"Gruppe {number}")))
            number++;
        return Texts.Format($"Gruppe {number}");
    }
}
