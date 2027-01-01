using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The campaigns in the language of the players. Translations are copies with the same asset names,
// so saves and online fights fit together and the assets in the project never change.
public static class TranslatedCampaigns
{
    private static CampaignLibrary _original;
    private static CampaignLibrary _copy;
    private static Language _language;

    public static CampaignLibrary Get(CampaignLibrary original)
    {
        if (Texts.Language == Language.German || original == null)
            return original;

        // The same copies after every fight, because the fight refers to them.
        if (_copy != null && _original == original && _language == Texts.Language)
            return _copy;

        (_original, _language) = (original, Texts.Language);
        var bosses = new Dictionary<BossData, BossData>();
        _copy = Copy(original);
        _copy.campaigns = original.campaigns.Select(campaign => Translate(campaign, bosses)).ToList();
        return _copy;
    }

    private static CampaignData Translate(CampaignData original, Dictionary<BossData, BossData> bosses)
    {
        CampaignData campaign = Copy(original);
        campaign.title = Texts.Get(original.title);
        foreach (CampaignBoss entry in campaign.bosses.Where(entry => entry.boss != null))
        {
            if (!bosses.TryGetValue(entry.boss, out BossData boss))
            {
                boss = Copy(entry.boss);
                BossTexts.Translate(boss);
                bosses[entry.boss] = boss;
            }
            entry.boss = boss;
        }
        return campaign;
    }

    private static T Copy<T>(T original) where T : ScriptableObject
    {
        T copy = Object.Instantiate(original);
        copy.name = original.name;
        // Loading another scene must not clean it up.
        copy.hideFlags = HideFlags.DontSave;
        return copy;
    }
}
