using System;
using UnityEngine;

// The monster of the quick game. It is never saved: it stays for a rematch until the next one is
// invented or the game is closed.
public sealed class QuickMonster
{
    private readonly BossPictures _pictures;

    public static QuickMonster Current { get; private set; }

    public BossData Boss { get; }

    // Boss information and fight need a campaign to return to.
    public CampaignData Campaign { get; }

    private QuickMonster(BossInvention invention, Func<string, BossData> findStandardBoss)
    {
        var boss = new CustomBoss(Guid.NewGuid().ToString("N"), invention.Boss);
        boss.Pictures.AddRange(invention.Pictures);
        _pictures = new BossPictures(_ => null, findStandardBoss);
        _pictures.Apply(boss);
        Boss = boss.Data;
        Campaign = ScriptableObject.CreateInstance<CampaignData>();
        Campaign.name = "QuickGame";
        Campaign.hideFlags = HideFlags.DontUnloadUnusedAsset;
    }

    public static bool Is(BossData boss) => boss != null && boss == Current?.Boss;

    // Only one is kept, because its pictures need a lot of memory.
    public static void Replace(BossInvention invention, Func<string, BossData> findStandardBoss)
    {
        Forget();
        Current = new QuickMonster(invention, findStandardBoss);
    }

    public static void Forget()
    {
        Current?._pictures.DisposeAll();
        Current = null;
    }

    // Static fields survive entering Play Mode without a domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Current = null;
}
