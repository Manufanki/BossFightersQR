using System;
using System.Runtime.InteropServices;
using UnityEngine;

public class WebGLImagePicker : MonoBehaviour, IRuntimeImagePicker
{
    private Action<RuntimeImageSelection> _onCompleted;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void BossFightersPickImage(string gameObjectName, string callbackMethod);
#endif

    public void PickImage(Action<RuntimeImageSelection> onCompleted)
    {
        _onCompleted = onCompleted;
#if UNITY_WEBGL && !UNITY_EDITOR
        BossFightersPickImage(gameObject.name, nameof(HandleBrowserImage));
#else
        Complete(new RuntimeImageSelection { Error = "Browser image selection is available in a WebGL build." });
#endif
    }

    public void HandleBrowserImage(string json)
    {
        BrowserImagePayload payload = JsonUtility.FromJson<BrowserImagePayload>(json);
        if (payload == null || payload.cancelled)
        {
            Complete(new RuntimeImageSelection { Cancelled = true });
            return;
        }

        try
        {
            Complete(new RuntimeImageSelection
            {
                Bytes = Convert.FromBase64String(payload.base64),
                FileName = payload.fileName,
                ContentType = payload.contentType
            });
        }
        catch (Exception exception)
        {
            Complete(new RuntimeImageSelection { Error = exception.Message });
        }
    }

    private void Complete(RuntimeImageSelection selection)
    {
        Action<RuntimeImageSelection> callback = _onCompleted;
        _onCompleted = null;
        callback?.Invoke(selection);
    }

    [Serializable]
    private class BrowserImagePayload
    {
        public string fileName = string.Empty;
        public string contentType = string.Empty;
        public string base64 = string.Empty;
        public bool cancelled = false;
    }
}