#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

// Camera access in the web player, see CameraBridge.jslib.
public sealed class BrowserCameraSource : ICameraSource
{
    [DllImport("__Internal")] private static extern void BFCamera_OpenDefault(int width, int height);
    [DllImport("__Internal")] private static extern void BFCamera_OpenIndex(int index, int width, int height);
    [DllImport("__Internal")] private static extern int BFCamera_GetState();
    [DllImport("__Internal")] private static extern int BFCamera_GetCount();
    [DllImport("__Internal")] private static extern int BFCamera_GetCurrentIndex();
    [DllImport("__Internal")] private static extern int BFCamera_IsRearCamera();
    [DllImport("__Internal")] private static extern void BFCamera_Close();
    [DllImport("__Internal")] private static extern int BFCamera_Grab(IntPtr buffer, int size, float section);

    private readonly int _width;
    private readonly int _height;

    public CameraState State => (CameraState)BFCamera_GetState();
    public bool CanSwitch => State == CameraState.Running && BFCamera_GetCount() > 1;
    public bool IsRearCamera => BFCamera_IsRearCamera() != 0;

    public BrowserCameraSource(int width, int height)
    {
        _width = width;
        _height = height;
    }

    public void Open() => BFCamera_OpenDefault(_width, _height);

    public void Switch() =>
        BFCamera_OpenIndex(CameraSelection.Next(BFCamera_GetCurrentIndex(), BFCamera_GetCount()), _width, _height);

    public bool TryGrab(Color32[] target, int size, float section)
    {
        GCHandle handle = GCHandle.Alloc(target, GCHandleType.Pinned);
        try
        {
            return BFCamera_Grab(handle.AddrOfPinnedObject(), size, section) != 0;
        }
        finally
        {
            handle.Free();
        }
    }

    public void Dispose() => BFCamera_Close();
}
#endif
