using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Fetches a campaign of somebody else with everything it needs. Nothing of it is saved on this device.
public static class CampaignLoader
{
    public static void Load(ICommunityService service, string id, Func<string, BossData> findStandardBoss, IReadOnlyList<CardData> gameCards, Action<CampaignContent, string> onDone) => service.ReadCampaign(id, reply =>
    {
        if (reply.error.Length > 0)
        {
            onDone(null, reply.error);
            return;
        }

        CampaignBundle bundle;
        var bosses = new List<CustomBoss>();
        var cards = new List<CustomCard>();
        try
        {
            bundle = CampaignBundle.Read(reply.data);
            foreach (CampaignBundle.Part part in bundle.bosses)
            {
                var boss = new CustomBoss(part.id, ScriptableObject.CreateInstance<BossData>());
                boss.Read(part.data);
                bosses.Add(boss);
            }
            foreach (CampaignBundle.Part part in bundle.cards)
            {
                var card = new CustomCard(part.id, ScriptableObject.CreateInstance<CardData>());
                card.Read(part.data);
                cards.Add(card);
            }
        }
        catch (Exception exception) when (exception is FormatException || exception is ArgumentException)
        {
            Debug.LogWarning($"[CampaignLoader] {id} cannot be read: {exception.Message}");
            onDone(null, CommunityErrors.Unreadable);
            return;
        }

        var files = new Dictionary<string, byte[]>();
        byte[] ReadPicture(string file) => files.TryGetValue(file, out byte[] bytes) ? bytes : null;
        var content = new CampaignContent(new CommunityEntry { id = id }.LocalId, bundle.plan, new CampaignSources
        {
            FindStandardBoss = findStandardBoss,
            GameCards = gameCards,
            FindBoss = name => bosses.Find(boss => boss.Data.name == name),
            FindCard = name => cards.Find(card => card.Data.name == name),
            BossPictures = new BossPictures(ReadPicture, findStandardBoss),
            CardPictures = new CardPictures(ReadPicture, name => gameCards.FirstOrDefault(card => card != null && card.name == name)),
            StoryPictures = new PictureCache(ReadPicture),
            ReadPicture = ReadPicture
        }, true);

        List<string> names = bosses.SelectMany(boss => boss.Pictures).Concat(cards.Select(card => card.Picture)).Concat(bundle.plan.Pictures.Select(picture => picture.upload))
            .Select(picture => picture.file).Where(file => file.Length > 0).Distinct().ToList();
        int open = names.Count;
        bool isComplete = true;
        void Finish()
        {
            // Somebody may have uploaded it past the editor. Broken bosses could stop the fight.
            bool isReady = isComplete && CampaignCheck.IsReady(content);
            onDone(isReady ? content : null, isReady ? string.Empty : isComplete ? CommunityErrors.Unreadable : CommunityErrors.NoConnection);
        }
        if (open == 0)
            Finish();
        foreach (string file in names)
            service.DownloadPicture(file, bytes =>
            {
                isComplete &= bytes != null;
                files[file] = bytes;
                if (--open == 0)
                    Finish();
            });
    });
}
