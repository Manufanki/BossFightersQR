using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Lets the player choose a picture of their device. Ask for the result every frame, because the
// window of the browser answers whenever it likes.
public static class ImagePicker
{
    public enum State { None, Waiting, Ready, Failed }

    // Enough for the largest screens the fight picture is made for.
    public const int MostPixels = 1600;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void BFFile_PickImage(int most);
    [DllImport("__Internal")] private static extern int BFFile_GetState();
    [DllImport("__Internal")] private static extern int BFFile_GetSize();
    [DllImport("__Internal")] private static extern void BFFile_Take(byte[] buffer);
    [DllImport("__Internal")] private static extern void BFFile_Keep();

    public static bool IsAvailable => true;
    public static State Current => (State)BFFile_GetState();
    public static void Open() => BFFile_PickImage(MostPixels);

    public static byte[] Take()
    {
        var bytes = new byte[BFFile_GetSize()];
        BFFile_Take(bytes);
        return bytes;
    }

    // Files written by the game are only safe after this.
    public static void KeepFiles() => BFFile_Keep();
#else
    private static byte[] _bytes;

    public static State Current { get; private set; }
    public static void KeepFiles() { }

    // Also for tests, which cannot open a window.
    public static void Offer(byte[] bytes)
    {
        _bytes = bytes;
        Current = State.Ready;
    }

    public static byte[] Take()
    {
        byte[] bytes = _bytes ?? Array.Empty<byte>();
        _bytes = null;
        Current = State.None;
        return bytes;
    }

#if UNITY_EDITOR
    public static bool IsAvailable => true;

    public static void Open()
    {
        string path = UnityEditor.EditorUtility.OpenFilePanel("Bild wählen", string.Empty, "png,jpg,jpeg");
        if (path.Length > 0)
            Offer(System.IO.File.ReadAllBytes(path));
    }
#else
    public static bool IsAvailable => false;
    public static void Open() { }
#endif
#endif
}
