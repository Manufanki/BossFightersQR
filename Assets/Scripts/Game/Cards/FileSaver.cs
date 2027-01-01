using System.IO;
using System.Linq;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Hands a file to the player: as a download in the browser, elsewhere in a folder that opens.
public static class FileSaver
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void BFFile_Save(string name, string type, byte[] bytes, int size);

    public static void SavePdf(string name, byte[] bytes) => BFFile_Save(Clean(name) + ".pdf", "application/pdf", bytes, bytes.Length);
#else
    public static string Folder => Path.Combine(Application.persistentDataPath, "Print");

    public static void SavePdf(string name, byte[] bytes)
    {
        Directory.CreateDirectory(Folder);
        string path = Path.Combine(Folder, Clean(name) + ".pdf");
        File.WriteAllBytes(path, bytes);
        if (!Application.isBatchMode)
            Application.OpenURL("file://" + path);
    }
#endif

    // Not every system allows every sign.
    public static string Clean(string name)
    {
        string clean = new string((name ?? string.Empty).Select(letter => char.IsLetterOrDigit(letter) ? letter : ' ').ToArray());
        clean = string.Join("-", clean.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
        return clean.Length > 0 ? clean : Texts.Get("Karte");
    }
}
