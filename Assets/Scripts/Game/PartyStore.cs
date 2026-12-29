using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Remembers the last group on the device, so nobody has to enter it twice.
public sealed class PartyStore
{
    [System.Serializable]
    private class MemberList
    {
        public List<PartyMember> members = new List<PartyMember>();
    }

    private readonly string _key;

    // Tests use their own key so they never touch the group of the players.
    public PartyStore(string key = "LastParty")
    {
        _key = key;
    }

    public bool HasParty => Read().members.Count > 0;

    public void LoadInto(Party party) => party.Load(Read().members);

    public void Save(Party party)
    {
        PlayerPrefs.SetString(_key, JsonUtility.ToJson(new MemberList { members = party.Members.ToList() }));
        PlayerPrefs.Save();
    }

    private MemberList Read() => JsonUtility.FromJson<MemberList>(PlayerPrefs.GetString(_key, "{}")) ?? new MemberList();
}
