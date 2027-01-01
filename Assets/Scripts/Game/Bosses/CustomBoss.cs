using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A boss made by the players, with everything the editor needs to go on working on it.
public sealed class CustomBoss
{
    [Serializable]
    private class Saved
    {
        public string changed = string.Empty;
        public List<BossPicture> pictures = new List<BossPicture>();
        public string boss = string.Empty;
        public OnlineCopy online = new OnlineCopy();
    }

    // Victories refer to the name of a boss, so it must not clash with a boss of the game.
    private const string NamePrefix = "custom-";

    public string Id { get; }
    public BossData Data { get; }
    // The time of the last change, in a form that can be sorted.
    public string Changed { get; private set; } = string.Empty;
    public List<BossPicture> Pictures { get; private set; } = new List<BossPicture>();

    // What the server has of this boss.
    public OnlineCopy Online { get; private set; } = new OnlineCopy();

    public CustomBoss(string id, BossData data)
    {
        Id = id;
        Data = data;
        data.name = NamePrefix + id;
        // The fight is another scene.
        data.hideFlags = HideFlags.DontUnloadUnusedAsset;
    }

    public static bool IsCustom(BossData boss) => boss != null && boss.name.StartsWith(NamePrefix, StringComparison.Ordinal);

    // The picture of a state of the boss, or of the boss itself for an empty name.
    public BossPicture FindPicture(string form) => Pictures.Find(picture => picture.form == form);

    public void MarkChanged() => Changed = DateTime.UtcNow.ToString("s");

    public string Write() => JsonUtility.ToJson(new Saved { changed = Changed, pictures = Pictures, boss = BossFormat.Write(Data), online = Online });

    // The same for the server, where the pictures have other names.
    public string WriteForServer(IReadOnlyDictionary<string, string> files) => JsonUtility.ToJson(new Saved
    {
        changed = Changed,
        pictures = UsedPictures.Select(picture => picture.WithFile(picture.file.Length > 0 ? files[picture.file] : string.Empty)).ToList(),
        boss = BossFormat.Write(Data)
    });

    // Pictures of states that were deleted stay in the list, so the deletion can be undone.
    public IEnumerable<BossPicture> UsedPictures => Pictures.Where(picture =>
        picture.form.Length == 0 && !picture.IsEmpty
        || (picture.file.Length > 0 || picture.monster.Length > 0) && Data.forms.Any(form => form.name == picture.form));

    // Throws a FormatException or an ArgumentException if the text is broken.
    public void Read(string text)
    {
        Saved saved = JsonUtility.FromJson<Saved>(text) ?? throw new FormatException("This is no boss.");
        BossFormat.Read(saved.boss, Data);
        Changed = saved.changed;
        Pictures = saved.pictures;
        Online = saved.online;
    }

    // Undoing a change does not undo an upload.
    public void ReadEarlier(string text)
    {
        OnlineCopy online = Online;
        Read(text);
        Online = online;
    }
}

// Where the picture of a boss comes from and which parts of it are shown.
[Serializable]
public class BossPicture
{
    public string form = string.Empty;
    // An uploaded picture of this boss, see BossStore.
    public string file = string.Empty;
    // Or the pictures of a boss of the game, by its asset name.
    public string template = string.Empty;
    // Or a monster from the kit, see MonsterLook.
    public string monster = string.Empty;
    public PictureCut upright = new PictureCut();
    public PictureCut wide = new PictureCut();

    public bool IsEmpty => file.Length == 0 && template.Length == 0 && monster.Length == 0;

    public BossPicture WithFile(string name) => new BossPicture { form = form, file = name, template = template, monster = monster, upright = upright, wide = wide };
}

// The version of a boss that everybody can play.
[Serializable]
public class OnlineCopy
{
    // The time of the last change that was uploaded, or empty.
    public string changed = string.Empty;
    // Pictures that are already there, by their names here and there.
    public List<OnlineFile> files = new List<OnlineFile>();
}

[Serializable]
public class OnlineFile
{
    public string here = string.Empty;
    public string there = string.Empty;
}

// Zoom 1 shows as much as fits into the frame. The position goes from 0 to 1, left to right and top to bottom.
[Serializable]
public class PictureCut
{
    public float x = 0.5f;
    public float y = 0.5f;
    public float zoom = 1;
}
