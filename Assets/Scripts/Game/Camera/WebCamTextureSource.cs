using System.Collections;
using System.Linq;
using UnityEngine;

// Camera access through Unity's WebCamTexture (editor, desktop, native mobile).
public sealed class WebCamTextureSource : ICameraSource
{
    private const string ChoiceKey = "BossFighters.camera";

    private readonly MonoBehaviour _host;
    private readonly int _configuredIndex;
    private readonly int _width;
    private readonly int _height;
    private readonly int _fps;
    private WebCamTexture _texture;
    private Coroutine _opening;
    private Color32[] _pixels;
    private int _currentIndex = -1;

    public CameraState State { get; private set; }
    public bool CanSwitch => State == CameraState.Running && WebCamTexture.devices.Length > 1;
    public bool IsRearCamera { get; private set; }

    public WebCamTextureSource(MonoBehaviour host, int configuredIndex, int width, int height, int fps)
    {
        _host = host;
        _configuredIndex = configuredIndex;
        _width = width;
        _height = height;
        _fps = fps;
    }

    public void Open() => StartOpening(false);
    public void Switch() => StartOpening(true);

    private void StartOpening(bool next)
    {
        if (_opening != null)
            _host.StopCoroutine(_opening);
        Release();
        State = CameraState.Starting;
        _opening = _host.StartCoroutine(OpenDevice(next));
    }

    private IEnumerator OpenDevice(bool next)
    {
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            State = CameraState.Denied;
            yield break;
        }

        WebCamDevice[] devices = WebCamTexture.devices;
        _currentIndex = next
            ? CameraSelection.Next(_currentIndex, devices.Length)
            : CameraSelection.Choose(devices.Select(device => new CameraInfo(device.name, device.isFrontFacing)).ToArray(),
                PlayerPrefs.GetString(ChoiceKey), Application.isMobilePlatform, _configuredIndex);
        if (_currentIndex < 0)
        {
            State = CameraState.NoCamera;
            yield break;
        }

        // Desktop webcams are often not reported as front facing although they are.
        IsRearCamera = Application.isMobilePlatform && !devices[_currentIndex].isFrontFacing;
        if (next)
            PlayerPrefs.SetString(ChoiceKey, devices[_currentIndex].name);

        _texture = new WebCamTexture(devices[_currentIndex].name, _width, _height, _fps);
        _texture.Play();

        // Unity reports 16x16 placeholder dimensions until the device actually delivers images.
        float timeout = Time.realtimeSinceStartup + 10f;
        while (_texture.width <= 16 && Time.realtimeSinceStartup < timeout)
            yield return null;

        State = _texture.width > 16 ? CameraState.Running : CameraState.Failed;
        if (State == CameraState.Failed)
            Release();
    }

    public bool TryGrab(Color32[] target, int size, float section)
    {
        if (State != CameraState.Running || !_texture.isPlaying)
            return false;

        int length = _texture.width * _texture.height;
        if (_pixels == null || _pixels.Length != length)
            _pixels = new Color32[length];

        _texture.GetPixels32(_pixels);
        CameraImage.CopyCentreSquare(_pixels, _texture.width, _texture.height, _texture.videoRotationAngle,
            _texture.videoVerticallyMirrored, target, size, section);
        return true;
    }

    private void Release()
    {
        if (_texture == null)
            return;

        _texture.Stop();
        Object.Destroy(_texture);
        _texture = null;
    }

    public void Dispose()
    {
        Release();
        State = CameraState.Off;
    }
}
