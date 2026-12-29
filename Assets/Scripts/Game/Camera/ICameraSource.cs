using System;
using UnityEngine;

// Values are shared with CameraBridge.jslib.
public enum CameraState
{
    Off = 0,
    Starting = 1,
    Running = 2,
    Denied = 3,
    NoCamera = 4,
    Failed = 5
}

// A camera that delivers small square images for QR decoding and the preview.
public interface ICameraSource : IDisposable
{
    CameraState State { get; }
    bool CanSwitch { get; }

    // Whether the camera faces away from the user. Its preview must not be mirrored.
    bool IsRearCamera { get; }

    // Asks for permission if needed and opens the camera chosen last time. On phones and
    // tablets the default is the front camera: the device lies on the table, facing up.
    void Open();

    // Opens the next available camera and remembers it.
    void Switch();

    // Copies the centre square of the current frame, upright, unmirrored and with rows from top
    // to bottom. section is the share of the square to copy, 1 = all of it. Returns false if
    // there is no picture.
    bool TryGrab(Color32[] target, int size, float section);
}
