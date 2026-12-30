using System;
using System.Collections.Generic;
using UnityEngine;

// Before there were groups, the app remembered one party and the victories of the device. They
// become the first group, once.
public static class OldSaveImport
{
    [Serializable]
    private class MemberList
    {
        public List<PartyMember> members = new List<PartyMember>();
    }

    // Tests use their own keys.
    public static void Run(GroupStore groups, IEnumerable<BossData> bosses, string partyKey = "LastParty", string progressPrefix = "Progress.")
    {
        if (!PlayerPrefs.HasKey(partyKey))
            return;

        if (groups.Groups.Count == 0)
        {
            MemberList old = JsonUtility.FromJson<MemberList>(PlayerPrefs.GetString(partyKey)) ?? new MemberList();
            HeroGroup group = groups.Create();
            group.members = old.members;
            foreach (BossData boss in bosses)
            {
                int stored = PlayerPrefs.GetInt(progressPrefix + boss.name, 0);
                if (stored > 0)
                    group.RecordVictory(boss, (Difficulty)(stored - 1));
                PlayerPrefs.DeleteKey(progressPrefix + boss.name);
            }
        }
        PlayerPrefs.DeleteKey(partyKey);
        groups.Save();
    }
}
