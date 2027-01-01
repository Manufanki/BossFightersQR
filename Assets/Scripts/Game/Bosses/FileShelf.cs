using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// A folder with everything the players made of one kind: a text file for each piece and its
// pictures. In the web version the browser keeps it.
public sealed class FileShelf
{
    private const string Ending = ".json";
    private const string PictureEnding = ".jpg";

    private readonly string _folder;

    // Files no version of the game could read. They stay where they are.
    public int Unreadable { get; private set; }

    public FileShelf(string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(_folder);
    }

    // Hands over the id and the text of every file.
    public void ReadAll(Action<string, string> read)
    {
        foreach (string path in Directory.GetFiles(_folder, "*" + Ending))
        {
            try
            {
                read(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path));
            }
            catch (Exception exception) when (exception is FormatException || exception is ArgumentException || exception is IOException)
            {
                Unreadable++;
                Debug.LogWarning($"[FileShelf] {Path.GetFileName(path)} cannot be read: {exception.Message}");
            }
        }
    }

    public void Write(string id, string text)
    {
        File.WriteAllText(GetPath(id + Ending), text);
        ImagePicker.KeepFiles();
    }

    public void Delete(string id)
    {
        File.Delete(GetPath(id + Ending));
        Tidy(id, Enumerable.Empty<BossPicture>());
    }

    // Returns the name to remember it by. Replaced pictures stay until Tidy, so a change can be undone.
    public string AddPicture(string id, byte[] jpeg)
    {
        string file = $"{id}-{Guid.NewGuid():N}{PictureEnding}";
        File.WriteAllBytes(GetPath(file), jpeg);
        return file;
    }

    public byte[] ReadPicture(string file)
    {
        string path = GetPath(Path.GetFileName(file));
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    // Removes the pictures that are no longer used.
    public void Tidy(string id, IEnumerable<BossPicture> used)
    {
        var files = new HashSet<string>(used.Select(picture => picture.file));
        foreach (string path in Directory.GetFiles(_folder, $"{id}-*{PictureEnding}"))
            if (!files.Contains(Path.GetFileName(path)))
                File.Delete(path);
        ImagePicker.KeepFiles();
    }

    private string GetPath(string file) => Path.Combine(_folder, file);
}
