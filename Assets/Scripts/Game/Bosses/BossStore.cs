using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The bosses the players made, as files on this device. In the web version the browser keeps them.
public sealed class BossStore
{
    private readonly FileShelf _shelf;
    private readonly List<CustomBoss> _bosses = new List<CustomBoss>();

    // The last changed boss comes first.
    public IEnumerable<CustomBoss> Bosses => _bosses.OrderByDescending(boss => boss.Changed, StringComparer.Ordinal);
    public int Unreadable => _shelf.Unreadable;

    // Tests use their own folder.
    public BossStore(string folder = null)
    {
        _shelf = new FileShelf(folder ?? Path.Combine(Application.persistentDataPath, "Bosses"));
        _shelf.ReadAll((id, text) =>
        {
            var boss = new CustomBoss(id, ScriptableObject.CreateInstance<BossData>());
            boss.Read(text);
            _bosses.Add(boss);
        });
    }

    public CustomBoss Find(string id) => _bosses.Find(boss => boss.Id == id);
    public CustomBoss FindByName(string name) => _bosses.Find(boss => boss.Data.name == name);

    // The boss belongs to the players from now on, with its own file.
    public CustomBoss Add(BossData data, IEnumerable<BossPicture> pictures = null)
    {
        var boss = new CustomBoss(Guid.NewGuid().ToString("N"), data);
        boss.Pictures.AddRange(pictures ?? Enumerable.Empty<BossPicture>());
        _bosses.Add(boss);
        Save(boss);
        return boss;
    }

    // A boss from the server with its pictures. Without an id it becomes a new boss.
    public CustomBoss Add(CustomBoss loaded, Func<string, byte[]> readPicture, string id = null)
    {
        var boss = new CustomBoss(id ?? Guid.NewGuid().ToString("N"), BossFormat.Read(BossFormat.Write(loaded.Data)));
        foreach (BossPicture picture in loaded.Pictures)
        {
            string file = picture.file.Length > 0 ? AddPicture(boss, readPicture(picture.file)) : string.Empty;
            boss.Pictures.Add(picture.WithFile(file));
            if (id != null && file.Length > 0)
                boss.Online.files.Add(new OnlineFile { here = file, there = picture.file });
        }
        _bosses.Add(boss);
        Save(boss);
        if (id != null)
            SaveOnline(boss, boss.Changed, boss.Online.files);
        return boss;
    }

    public CustomBoss Copy(CustomBoss boss)
    {
        BossData data = BossFormat.Read(BossFormat.Write(boss.Data));
        data.bossName = Texts.Format($"{data.bossName} (Kopie)");
        CustomBoss copy = Add(data, boss.Pictures.Select(picture => JsonUtility.FromJson<BossPicture>(JsonUtility.ToJson(picture))));
        // Every boss has its own files, so deleting one never takes the picture of the other.
        foreach (BossPicture picture in copy.Pictures.Where(picture => picture.file.Length > 0))
            picture.file = AddPicture(copy, ReadPicture(picture.file) ?? Array.Empty<byte>());
        Save(copy);
        return copy;
    }

    public void Save(CustomBoss boss)
    {
        boss.MarkChanged();
        Write(boss);
    }

    // Remembers what the server has now, or that it has nothing any more.
    public void SaveOnline(CustomBoss boss, string changed, List<OnlineFile> files)
    {
        boss.Online.changed = changed;
        boss.Online.files = files;
        // The boss may have been deleted while it was on its way.
        if (_bosses.Contains(boss))
            Write(boss);
    }

    private void Write(CustomBoss boss) => _shelf.Write(boss.Id, boss.Write());

    public void Delete(CustomBoss boss)
    {
        _bosses.Remove(boss);
        _shelf.Delete(boss.Id);
    }

    public string AddPicture(CustomBoss boss, byte[] jpeg) => _shelf.AddPicture(boss.Id, jpeg);
    public byte[] ReadPicture(string file) => _shelf.ReadPicture(file);
    public void Tidy(CustomBoss boss) => _shelf.Tidy(boss.Id, boss.Pictures);
}
