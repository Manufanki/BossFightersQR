using UnityEngine;
using UnityEngine.UIElements;

// Camera preview for aiming at a card, plus starting, retrying and switching the camera.
public sealed class CameraView : HudView
{
    private readonly QRCodeReader _reader;
    private readonly Image _preview;
    private readonly Label _status;
    private readonly Button _startButton;
    private readonly Button _switchButton;

    public CameraView(VisualElement root, GameSession session, QRCodeReader reader) : base(session)
    {
        _reader = reader;
        _preview = root.Q<Image>("camera-preview");
        _status = root.Q<Label>("camera-status");
        _startButton = root.Q<Button>("camera-start-button");
        _switchButton = root.Q<Button>("camera-switch-button");

        if (reader == null)
        {
            root.Q("camera-panel").style.display = DisplayStyle.None;
            return;
        }

        _preview.scaleMode = ScaleMode.ScaleAndCrop;
        Bind(() => _startButton.clicked += reader.OpenCamera, () => _startButton.clicked -= reader.OpenCamera);
        Bind(() => _switchButton.clicked += reader.SwitchCamera, () => _switchButton.clicked -= reader.SwitchCamera);
        Bind(() => reader.OnCameraChanged += Refresh, () => reader.OnCameraChanged -= Refresh);
        Bind(() => session.OnScanWindowUpdated += HandleScanWindow, () => session.OnScanWindowUpdated -= HandleScanWindow);
        Refresh();
    }

    private void HandleScanWindow(bool isOpen) => Refresh();

    private void Refresh()
    {
        CameraState state = _reader.CameraState;
        bool isRunning = state == CameraState.Running;

        // The picture is only refreshed while a card may be scanned.
        _preview.image = isRunning ? _reader.Preview : null;
        // Texture rows run from top to bottom. A front camera is shown like a mirror, which makes
        // it easier to move a card to the right place; decoding uses the unmirrored picture.
        _preview.uv = _reader.IsRearCamera ? new Rect(0, 1, 1, -1) : new Rect(1, 1, -1, -1);
        _preview.EnableInClassList("camera-preview--paused", !Session.CanScanCard);

        _status.text = Describe(state, Session.CanScanCard);
        SetVisible(_status, _status.text.Length > 0);
        _startButton.text = state == CameraState.Off ? "Start camera" : "Try again";
        SetVisible(_startButton, !isRunning && state != CameraState.Starting);
        SetVisible(_switchButton, _reader.CanSwitchCamera);
    }

    public static string Describe(CameraState state, bool canScan)
    {
        switch (state)
        {
            case CameraState.Off: return "The camera scans your cards.";
            case CameraState.Starting: return "Starting camera...";
            case CameraState.Running: return canScan ? string.Empty : "Camera ready";
            case CameraState.Denied: return "Camera access was denied. Allow it in the browser or device settings.";
            case CameraState.NoCamera: return "No camera found.";
            default: return "The camera stopped or is used by another app.";
        }
    }

    private static void SetVisible(VisualElement element, bool visible) =>
        element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
}
