using System;

public interface IRuntimeImagePicker
{
    void PickImage(Action<RuntimeImageSelection> onCompleted);
}

public sealed class RuntimeImageSelection
{
    public byte[] Bytes { get; set; }
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public string Error { get; set; }
    public bool Cancelled { get; set; }
}