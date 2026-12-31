using System;
using UnityEngine;

// Runs the camera and reports scanned QR codes. Each code is reported once; scanning pauses
// until SetScanningEnabled(true) opens the next scan window.
public class QRCodeReader : MonoBehaviour
{
    // Edge length of the decoded image, small enough to decode on a phone. Attempts alternate
    // between the whole picture (card close to the camera) and its centre at full camera
    // resolution (card held about 30 cm away, where the code covers only a few pixels).
    private const int ImageSize = 640;
    private const float CentreSection = 0.6f;

    // While paused, only which card is still there matters.
    private const float PausedDecodeInterval = 0.4f;

    private const int PreviewSize = 256;
    private const float PreviewInterval = 1f / 15f;

    [Tooltip("Index into WebCamTexture.devices of the camera to use. Phones and tablets prefer the front camera. Not used in the web player.")]
    [SerializeField] private int cameraIndex = 0;
    [SerializeField] private int requestedWidth = 1920;
    [SerializeField] private int requestedHeight = 1080;
    [SerializeField] private int requestedFPS = 30;
    [SerializeField] private bool showWebcamView = false;
    [SerializeField] private bool enableDebugLogs = false;
    [Tooltip("Seconds between decode attempts. Lower = faster but more CPU.")]
    [SerializeField] private float decodeInterval = 0.1f;

    private readonly Color32[] _pixels = new Color32[ImageSize * ImageSize];
    private readonly Color32[] _previewPixels = new Color32[PreviewSize * PreviewSize];
    private readonly QrDecoder _decoder = new QrDecoder();
    private ICameraSource _camera;
    private Texture2D _preview;
    private CameraState _reportedState;
    private float _lastDecodeTime;
    private float _lastPreviewTime;
    private bool _useCentre;
    private bool _waitingForScan = true;

    public event Action<string> OnQRCodeScanned;
    // A code seen while scanning is paused.
    public event Action<string> OnCodeSeenWhilePaused;
    public event Action OnCameraChanged;

    public bool IsScanningEnabled { get; private set; } = true;
    public CameraState CameraState => _camera?.State ?? CameraState.Off;
    public bool CanSwitchCamera => _camera != null && _camera.CanSwitch;
    public bool IsRearCamera => _camera != null && _camera.IsRearCamera;

    // False saves the work for a picture nobody sees. Scanning goes on.
    public bool IsPreviewEnabled { get; set; } = true;

    // The picture the camera sees, not mirrored. Rows run from top to bottom, so it has to be drawn flipped.
    public Texture2D Preview => _preview;

    private void Start()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Browsers want the camera request to follow a tap, so the HUD offers a button there.
        // A camera that was opened in the previous scene is still running and is used again.
        _camera = CreateCamera();
        ReportCameraChange();
#else
        OpenCamera();
#endif
    }

    // Asks for permission if necessary. Call again to retry after an error.
    public void OpenCamera()
    {
        _camera ??= CreateCamera();
        _camera.Open();
        ReportCameraChange();
    }

    public void SwitchCamera()
    {
        if (!CanSwitchCamera)
            return;

        _camera.Switch();
        ReportCameraChange();
    }

    private ICameraSource CreateCamera()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return new BrowserCameraSource(requestedWidth, requestedHeight);
#else
        return new WebCamTextureSource(this, cameraIndex, requestedWidth, requestedHeight, requestedFPS);
#endif
    }

    private void Update()
    {
        if (_camera == null)
            return;

        if (_camera.State != _reportedState)
            ReportCameraChange();

        bool isPaused = !IsScanningEnabled || !_waitingForScan;
        if (!isPaused && IsPreviewEnabled && Time.unscaledTime - _lastPreviewTime >= PreviewInterval)
            UpdatePreview();

        // Realtime, so that slow phones still get time to draw between two attempts.
        if (Time.realtimeSinceStartup - _lastDecodeTime < (isPaused ? PausedDecodeInterval : decodeInterval))
            return;

        _useCentre = !_useCentre;
        if (!_camera.TryGrab(_pixels, ImageSize, _useCentre ? CentreSection : 1f))
            return;

        string text = _decoder.Decode(_pixels, ImageSize, ImageSize);
        _lastDecodeTime = Time.realtimeSinceStartup;
        if (text == null)
            return;

        if (isPaused)
            ReportWhilePaused(text);
        else
            Report(text);
    }

    // Lets tests hold a card in front of the paused reader.
    public void ReportWhilePaused(string text) => OnCodeSeenWhilePaused?.Invoke(text);

    // Reports the code once, then waits until the next scan window opens. Also lets tests scan.
    public void Report(string text)
    {
        _waitingForScan = false;
        Log($"QR code found: {text}");
        OnQRCodeScanned?.Invoke(text);
    }

    private void ReportCameraChange()
    {
        _reportedState = CameraState;
        Log($"Camera state: {_reportedState}");
        OnCameraChanged?.Invoke();
    }

    private void UpdatePreview()
    {
        _lastPreviewTime = Time.unscaledTime;
        if (!_camera.TryGrab(_previewPixels, PreviewSize, 1f))
            return;

        bool isNew = _preview == null;
        if (isNew)
            _preview = new Texture2D(PreviewSize, PreviewSize, TextureFormat.RGBA32, false);

        _preview.SetPixels32(_previewPixels);
        _preview.Apply(false);
        if (isNew)
            OnCameraChanged?.Invoke();
    }

    private void Log(string message)
    {
        if (enableDebugLogs)
            Debug.Log($"[QRCodeReader] {message}");
    }

    public void SetScanningEnabled(bool isEnabled)
    {
        bool isChange = IsScanningEnabled != isEnabled;
        IsScanningEnabled = isEnabled;
        if (isEnabled)
            _waitingForScan = true;
        if (isChange)
            OnCameraChanged?.Invoke();
    }

    private void OnGUI()
    {
        if (!showWebcamView || _preview == null)
            return;

        float size = Mathf.Min(Screen.width, Screen.height);
        var rect = new Rect((Screen.width - size) * 0.5f, (Screen.height - size) * 0.5f, size, size);
        GUI.DrawTextureWithTexCoords(rect, _preview, new Rect(0, 1, 1, -1));
    }

    private void OnDestroy()
    {
        // In the browser the next scene takes over the open camera, see Start.
#if !UNITY_WEBGL || UNITY_EDITOR
        _camera?.Dispose();
#endif
        if (_preview != null)
            Destroy(_preview);
    }
}
