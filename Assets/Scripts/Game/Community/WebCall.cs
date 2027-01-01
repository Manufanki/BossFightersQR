using System;
using UnityEngine.Networking;

// One request to the server of the game.
public sealed class WebCall : IDisposable
{
    private const int TimeoutSeconds = 30;

    private readonly UnityWebRequest _web;

    public bool IsDone => _web.result == UnityWebRequest.Result.Success;
    // The server has answered, but does not want to.
    public bool IsRefused => _web.responseCode >= 400 && _web.responseCode < 500;
    public long Code => _web.responseCode;
    public string Text => _web.downloadHandler.text;
    public byte[] Bytes => _web.downloadHandler.data;

    public WebCall(string method, string path, byte[] body = null, string kind = null)
    {
        _web = new UnityWebRequest($"{SupabaseProject.Url}/{path}", method) { downloadHandler = new DownloadHandlerBuffer(), timeout = TimeoutSeconds };
        if (body == null)
            return;
        _web.uploadHandler = new UploadHandlerRaw(body);
        _web.SetRequestHeader("Content-Type", kind);
    }

    public void SetHeader(string name, string value) => _web.SetRequestHeader(name, value);

    // Without a token the server sees somebody who is not signed in.
    public UnityWebRequestAsyncOperation Send(string token)
    {
        _web.SetRequestHeader("apikey", SupabaseProject.PublicKey);
        if (!string.IsNullOrEmpty(token))
            _web.SetRequestHeader("Authorization", $"Bearer {token}");
        return _web.SendWebRequest();
    }

    public void Dispose() => _web.Dispose();
}
