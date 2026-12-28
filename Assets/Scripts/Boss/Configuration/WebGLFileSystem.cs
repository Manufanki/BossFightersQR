using System.Runtime.InteropServices;

public static class WebGLFileSystem
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void BossFightersSyncFileSystem();
#endif

    public static void Sync()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        BossFightersSyncFileSystem();
#endif
    }
}