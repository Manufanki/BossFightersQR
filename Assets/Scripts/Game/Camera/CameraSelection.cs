using System.Collections.Generic;

public readonly struct CameraInfo
{
    public string Name { get; }
    public bool IsFrontFacing { get; }

    public CameraInfo(string name, bool isFrontFacing)
    {
        Name = name;
        IsFrontFacing = isFrontFacing;
    }
}

// Decides which camera to use. Pure functions without any device access.
public static class CameraSelection
{
    // The camera chosen last time wins. Otherwise phones and tablets use the front camera,
    // because they lie on the table with the rear camera covered; desktops use the configured
    // webcam. Returns -1 if there is no camera.
    public static int Choose(IReadOnlyList<CameraInfo> cameras, string rememberedName, bool isHandheld, int configuredIndex)
    {
        if (cameras.Count == 0)
            return -1;

        for (int i = 0; i < cameras.Count; i++)
        {
            if (!string.IsNullOrEmpty(rememberedName) && cameras[i].Name == rememberedName)
                return i;
        }

        for (int i = 0; isHandheld && i < cameras.Count; i++)
        {
            if (cameras[i].IsFrontFacing)
                return i;
        }
        return configuredIndex >= 0 && configuredIndex < cameras.Count ? configuredIndex : 0;
    }

    // The camera after the current one, wrapping around. An unknown current camera (-1)
    // starts at the first.
    public static int Next(int currentIndex, int count) => count <= 0 ? -1 : (currentIndex + 1) % count;
}
