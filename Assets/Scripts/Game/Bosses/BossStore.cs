using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The bosses the players made, as files on this device. In the web version the browser keeps them.
public sealed class BossStore
{
    private const string Ending = ".json";
    private const string PictureEnding = ".jpg";

    private readonly string _folder;
    private readonly List<CustomBoss> _bosses = new List<CustomBoss>();

    // The last changed boss comes first.
    public IEnumerable<CustomBoss> Bosses => _bosses.OrderByDescending(boss => boss.Changed, StringComparer.Ordinal);

    // Files no version of the game could read. They stay where they are.
    public int Unreadable { get; private set; }

    // Tests use their own folder.
    public BossStore(string folder = null)
    {
        _folder = folder ?? Path.Combine(Application.persistentDataPath, "Bosses");
        Directory.CreateDirectory(_folder);
        foreach (string path in Directory.GetFiles(_folder, "*" + Ending))
            Load(path);
    }

    private void Load(string path)
    {
        var boss = new CustomBoss(Path.GetFileNameWithoutExtension(path), ScriptableObject.CreateInstance<BossData>());
        try
        {
            boss.Read(File.ReadAllText(path));
            _bosses.Add(boss);
        }
        catch (Exception exception) when (exception is FormatException || exception is ArgumentException || exception is IOException)
        {
            Unreadable++;
            Debug.LogWarning($"[BossStore] {Path.GetFileName(path)} cannot be read: {exception.Message}");
        }
    }

    public CustomBoss Find(string id) => _bosses.Find(boss => boss.Id == id);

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
        data.bossName = $"{data.bossName} (Kopie)";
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

    private void Write(CustomBoss boss)
    {
        File.WriteAllText(GetPath(boss.Id + Ending), boss.Write());
        ImagePicker.KeepFiles();
    }

    public void Delete(CustomBoss boss)
    {
        _bosses.Remove(boss);
        File.Delete(GetPath(boss.Id + Ending));
        foreach (string picture in Directory.GetFiles(_folder, $"{boss.Id}-*{PictureEnding}"))
            File.Delete(picture);
        ImagePicker.KeepFiles();
    }

    // Returns the name to remember it by. Replaced pictures stay until Tidy, so a change can be undone.
    public string AddPicture(CustomBoss boss, byte[] jpeg)
    {
        string file = $"{boss.Id}-{Guid.NewGuid():N}{PictureEnding}";
        File.WriteAllBytes(GetPath(file), jpeg);
        return file;
    }

    public byte[] ReadPicture(string file)
    {
        string path = GetPath(Path.GetFileName(file));
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    // Removes the pictures the boss no longer uses.
    public void Tidy(CustomBoss boss)
    {
        foreach (string path in Directory.GetFiles(_folder, $"{boss.Id}-*{PictureEnding}"))
            if (!boss.Pictures.Exists(picture => picture.file == Path.GetFileName(path)))
                File.Delete(path);
        ImagePicker.KeepFiles();
    }

    private string GetPath(string file) => Path.Combine(_folder, file);
}
