using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// The lobbies in the database, see Tools/LobbyServer. Every request calls one of its functions.
public sealed class OnlineServer : ILobbyService
{
    // Address and public key of the Supabase project. The key may be known to everybody: the
    // database only offers the functions of the lobby.
    private const string Url = "https://tbzswtgodsfpdcfauhlr.supabase.co";
    private const string PublicKey = "sb_publishable_UTqF3HP8t4NqRlm5vKR3oQ_ZUlbn3p-";

    private const string SecretKey = "LobbySecret";
    private const int TimeoutSeconds = 10;

    private readonly MonoBehaviour _runner;
    private readonly string _secret;

    [Serializable]
    private class Request
    {
        public string p_secret;
    }

    [Serializable]
    private class CreateRequest : Request
    {
        public string p_kind;
        public string p_data;
    }

    [Serializable]
    private class ReadRequest : Request
    {
        public string p_code;
        public int p_after;
    }

    [Serializable]
    private class SendRequest : ReadRequest
    {
        public string p_kind;
        public string p_data;
    }

    public static bool IsSetUp => GetUrl().Length > 0;

    public OnlineServer(MonoBehaviour runner)
    {
        _runner = runner;
        // Whoever knows it plays the heroes of this device, so it never leaves for anybody but the server.
        _secret = PlayerPrefs.GetString(SecretKey, string.Empty);
        if (_secret.Length > 0)
            return;

        _secret = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        PlayerPrefs.SetString(SecretKey, _secret);
        PlayerPrefs.Save();
    }

    public void Create(string kind, string data, Action<LobbyReply> onReply) =>
        Call("lobby_create", new CreateRequest { p_secret = _secret, p_kind = kind, p_data = data }, onReply);

    public void Send(string code, string kind, string data, int after, Action<LobbyReply> onReply) =>
        Call("lobby_send", new SendRequest { p_secret = _secret, p_code = code, p_kind = kind, p_data = data, p_after = after }, onReply);

    public void Read(string code, int after, Action<LobbyReply> onReply) =>
        Call("lobby_read", new ReadRequest { p_secret = _secret, p_code = code, p_after = after }, onReply);

    private void Call(string function, Request request, Action<LobbyReply> onReply) => _runner.StartCoroutine(Post(function, request, onReply));

    private static IEnumerator Post(string function, Request request, Action<LobbyReply> onReply)
    {
        using var web = new UnityWebRequest($"{GetUrl()}/rpc/{function}", UnityWebRequest.kHttpVerbPOST)
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(request))),
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = TimeoutSeconds
        };
        web.SetRequestHeader("Content-Type", "application/json");
        if (PublicKey.Length > 0)
            web.SetRequestHeader("apikey", PublicKey);
        yield return web.SendWebRequest();

        LobbyReply reply = null;
        if (web.result == UnityWebRequest.Result.Success)
        {
            try
            {
                reply = JsonUtility.FromJson<LobbyReply>(web.downloadHandler.text);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("[OnlineServer] The answer is not readable.");
            }
        }
        onReply(reply ?? new LobbyReply { error = LobbyErrors.NoConnection });
    }

    // A game that runs on this computer may use a server on this computer, for tests.
    private static string GetUrl()
    {
        bool isLocal = Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out Uri page) && page.IsLoopback;
        string local = isLocal ? LobbyLink.ReadParameter(Application.absoluteURL, "server=") : string.Empty;
        return local.Length > 0 ? local : Url.Length > 0 ? $"{Url}/rest/v1" : string.Empty;
    }
}
