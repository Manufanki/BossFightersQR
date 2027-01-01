using System;
using System.Collections.Generic;
using System.Linq;

// Brings a boss to the server: first the pictures that are not there yet, then the boss itself.
public sealed class BossUploader
{
    private readonly ICommunityService _service;
    private readonly BossStore _store;
    private readonly BossPictures _pictures;

    public BossUploader(ICommunityService service, BossStore store, BossPictures pictures)
    {
        _service = service;
        _store = store;
        _pictures = pictures;
    }

    // Progress goes from 0 to 1. The answer is empty or an error.
    public void Upload(CustomBoss boss, string author, Action<float> onProgress, Action<string> onDone)
    {
        string changed = boss.Changed;
        List<BossPicture> used = boss.UsedPictures.ToList();
        Dictionary<string, string> known = boss.Online.files.ToDictionary(file => file.here, file => file.there);
        var files = new Dictionary<string, string>();
        var waiting = new Queue<(string Path, byte[] Jpeg)>();
        foreach (string file in used.Select(picture => picture.file).Where(file => file.Length > 0).Distinct())
        {
            if (known.TryGetValue(file, out string there) && there.StartsWith(_service.PersonId + "/", StringComparison.Ordinal))
            {
                files[file] = there;
                continue;
            }
            byte[] jpeg = PictureSize.Fit(_store.ReadPicture(file));
            if (jpeg == null)
            {
                onDone("refused");
                return;
            }
            files[file] = CreatePath();
            waiting.Enqueue((files[file], jpeg));
        }

        BossPicture main = used.Find(picture => picture.form.Length == 0);
        string banner = string.Empty;
        if (main != null && main.file.Length > 0)
        {
            banner = CreatePath();
            waiting.Enqueue((banner, PictureSize.CreateBanner(_pictures.GetOriginal(main.file), main.wide)));
        }

        var upload = new CommunityUpload
        {
            p_id = boss.Id,
            p_author = author,
            p_name = boss.Data.bossName,
            p_rank = boss.Data.rank,
            p_health = boss.Data.maxHP,
            p_banner = banner,
            p_template = main == null || main.file.Length > 0 ? string.Empty : main.monster.Length > 0 ? main.monster : main.template,
            p_pictures = files.Values.ToList(),
            p_data = boss.WriteForServer(files)
        };
        int all = waiting.Count + 1;
        Next();

        void Next()
        {
            onProgress(1 - (waiting.Count + 1f) / all);
            if (waiting.Count == 0)
            {
                _service.Publish(upload, Finish);
                return;
            }
            (string path, byte[] jpeg) = waiting.Dequeue();
            _service.UploadPicture(path, jpeg, error =>
            {
                if (error.Length > 0)
                    onDone(error);
                else
                    Next();
            });
        }

        void Finish(CommunityReply reply)
        {
            if (reply.error.Length == 0)
                _store.SaveOnline(boss, changed, files.Select(file => new OnlineFile { here = file.Key, there = file.Value }).ToList());
            onDone(reply.error);
        }
    }

    public void Remove(CommunityEntry entry, Action<string> onDone) => _service.Remove(entry.id, reply =>
    {
        bool isGone = reply.error.Length == 0 || reply.error == CommunityErrors.Unknown;
        CustomBoss boss = _store.Find(entry.LocalId);
        if (isGone && boss != null)
            _store.SaveOnline(boss, string.Empty, new List<OnlineFile>());
        onDone(isGone ? string.Empty : reply.error);
    });

    private string CreatePath() => $"{_service.PersonId}/{Guid.NewGuid():N}.jpg";
}
