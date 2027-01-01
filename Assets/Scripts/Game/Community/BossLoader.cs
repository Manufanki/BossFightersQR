using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A boss of somebody else, complete with its pictures. Nothing of it is saved on this device.
public sealed class LoadedBoss
{
    public CustomBoss Boss;
    public Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
    public byte[] ReadPicture(string file) => Files.TryGetValue(file, out byte[] bytes) ? bytes : null;
}

public static class BossLoader
{
    public static void Load(ICommunityService service, CommunityEntry entry, Action<LoadedBoss, string> onDone) => service.Read(entry.id, reply =>
    {
        if (reply.error.Length > 0)
        {
            onDone(null, reply.error);
            return;
        }

        var loaded = new LoadedBoss { Boss = new CustomBoss(entry.LocalId, ScriptableObject.CreateInstance<BossData>()) };
        try
        {
            loaded.Boss.Read(reply.data);
        }
        catch (Exception exception) when (exception is FormatException || exception is ArgumentException)
        {
            Debug.LogWarning($"[BossLoader] {entry.id} cannot be read: {exception.Message}");
            onDone(null, CommunityErrors.Unreadable);
            return;
        }
        // Somebody may have uploaded it past the editor. Broken bosses could stop the fight.
        if (BossCheck.Run(loaded.Boss.Data).Count > 0)
        {
            onDone(null, CommunityErrors.Unreadable);
            return;
        }

        List<string> files = loaded.Boss.Pictures.Select(picture => picture.file).Where(file => file.Length > 0).Distinct().ToList();
        int open = files.Count;
        if (open == 0)
        {
            onDone(loaded, string.Empty);
            return;
        }
        bool isComplete = true;
        foreach (string file in files)
            service.DownloadPicture(file, bytes =>
            {
                isComplete &= bytes != null;
                loaded.Files[file] = bytes;
                if (--open == 0)
                    onDone(isComplete ? loaded : null, isComplete ? string.Empty : CommunityErrors.NoConnection);
            });
    });
}
