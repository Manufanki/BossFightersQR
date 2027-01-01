using UnityEngine;
using UnityEngine.UIElements;

// Camera preview for aiming at a card, plus starting, retrying and switching the camera.
public sealed class CameraView : UiView
{
    private readonly QRCodeReader _reader;
    private readonly GameSettings _settings;
    private readonly VisualElement _panel;
    private readonly Image _preview;
    private readonly Label _status;
    private readonly Button _startButton;
    private readonly Button _switchButton;

    public CameraView(VisualElement root, QRCodeReader reader, GameSettings settings)
    {
        _settings = settings;
        _panel = root.Q("camera-panel");
        _reader = reader;
        _preview = root.Q<Image>("camera-preview");
        _status = root.Q<Label>("camera-status");
        _startButton = root.Q<Button>("camera-start-button");
        _switchButton = root.Q<Button>("camera-switch-button");

        if (reader == null)
        {
            SetVisible(_panel, false);
            return;
        }

        _preview.scaleMode = ScaleMode.ScaleAndCrop;
        Bind(() => _startButton.clicked += reader.OpenCamera, () => _startButton.clicked -= reader.OpenCamera);
        Bind(() => _switchButton.clicked += reader.SwitchCamera, () => _switchButton.clicked -= reader.SwitchCamera);
        Bind(() => reader.OnCameraChanged += Refresh, () => reader.OnCameraChanged -= Refresh);
        Bind(() => settings.OnChanged += Refresh, () => settings.OnChanged -= Refresh);
        Refresh();
    }

    private void Refresh()
    {
        CameraState state = _reader.CameraState;
        bool isRunning = state == CameraState.Running;

        // Even without the picture, the players have to start the camera and to see its errors.
        SetVisible(_panel, _settings.ShowCameraPicture || !isRunning);
        _reader.IsPreviewEnabled = _settings.ShowCameraPicture;

        // The picture is only refreshed while a card may be scanned.
        _preview.image = isRunning ? _reader.Preview : null;
        // Texture rows run from top to bottom. A front camera is shown like a mirror, which makes
        // it easier to move a card to the right place; decoding uses the unmirrored picture.
        _preview.uv = _reader.IsRearCamera ? new Rect(0, 1, 1, -1) : new Rect(1, 1, -1, -1);
        _preview.EnableInClassList("camera-preview--paused", !_reader.IsScanningEnabled);

        _status.text = Describe(state, _reader.IsScanningEnabled);
        SetVisible(_status, _status.text.Length > 0);
        _startButton.text = state == CameraState.Off ? Texts.Get("Kamera starten") : Texts.Get("Erneut versuchen");
        SetVisible(_startButton, !isRunning && state != CameraState.Starting);
        SetVisible(_switchButton, _reader.CanSwitchCamera);
    }

    public static string Describe(CameraState state, bool canScan)
    {
        switch (state)
        {
            case CameraState.Off: return Texts.Get("Die Kamera scannt eure Karten.");
            case CameraState.Starting: return Texts.Get("Kamera startet ...");
            case CameraState.Running: return canScan ? string.Empty : Texts.Get("Kamera bereit");
            case CameraState.Denied: return Texts.Get("Der Zugriff auf die Kamera wurde abgelehnt. Erlaubt ihn in den Einstellungen des Browsers oder Geräts.");
            case CameraState.NoCamera: return Texts.Get("Keine Kamera gefunden.");
            default: return Texts.Get("Die Kamera wurde beendet oder wird von einer anderen App benutzt.");
        }
    }
}
