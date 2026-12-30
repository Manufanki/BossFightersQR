using System;
using System.Collections.Generic;

// The best victory of a group over one boss.
[Serializable]
public class BossVictory
{
    // The asset name identifies a boss, so its display name may change.
    public string boss;
    public Difficulty difficulty;
}

// Players who fight together: their seats, their rank and the bosses they have defeated. The
// rank decides which hero and class cards they use. A class because JsonUtility stores it.
[Serializable]
public class HeroGroup
{
    public const int MaxRank = 10;

    public string id = string.Empty;
    public string name = string.Empty;
    public int rank;
    public List<PartyMember> members = new List<PartyMember>();
    public List<BossVictory> victories = new List<BossVictory>();

    // Also changed by hand, for groups that already played without this app.
    public void SetRank(int value) => rank = Math.Max(0, Math.Min(MaxRank, value));

    // Null if the group never defeated the boss.
    public Difficulty? GetBestVictory(BossData boss) => FindVictory(boss)?.difficulty;

    // The rank is the highest rank of a defeated boss, as in the rulebook: after boss 3 the
    // heroes get their cards with 3 stars.
    public void RecordVictory(BossData boss, Difficulty difficulty)
    {
        BossVictory victory = FindVictory(boss);
        if (victory == null)
            victories.Add(new BossVictory { boss = boss.name, difficulty = difficulty });
        else if (difficulty > victory.difficulty)
            victory.difficulty = difficulty;

        SetRank(Math.Max(rank, boss.rank));
    }

    private BossVictory FindVictory(BossData boss) => victories.Find(victory => victory.boss == boss.name);
}
