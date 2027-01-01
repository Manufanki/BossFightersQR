using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Who is signed in on this device. Only needed for uploading. Signing in leaves the page for
// Google and comes back with a code, which is worth nothing without the secret that stayed here.
public sealed class OnlineAccount
{
    [Serializable]
    private class User
    {
        public string id = string.Empty;
    }

    [Serializable]
    private class Session
    {
        public string access_token = string.Empty;
        public string refresh_token = string.Empty;
        public int expires_in;
        public long ends;
        public User user = new User();
    }

    [Serializable]
    private class CodeRequest
    {
        public string auth_code;
        public string code_verifier;
    }

    [Serializable]
    private class RefreshRequest
    {
        public string refresh_token;
    }

    private const string SessionKey = "OnlineAccount";
    private const int SecondsToSpare = 60;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void BFAccount_Leave(string address, string secret, string note);
    [DllImport("__Internal")] private static extern string BFAccount_TakeSecret();
    [DllImport("__Internal")] private static extern string BFAccount_TakeNote();
    [DllImport("__Internal")] private static extern void BFAccount_CleanAddress();

    public static bool IsAvailable => true;
#else
    // Google only comes back to the web version.
    public static bool IsAvailable => false;
#endif

    private Session _session;

    public bool IsSignedIn => _session != null;
    public string PersonId => _session?.user.id ?? string.Empty;

    public OnlineAccount()
    {
        string saved = PlayerPrefs.GetString(SessionKey, string.Empty);
        if (saved.Length > 0)
            _session = Parse(saved);
    }

    // The note comes back after signing in, so the players can go on where they were.
    public static void SignIn(string note)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string secret = CreateSecret();
        string home = Application.absoluteURL.Split('?', '#')[0];
        BFAccount_Leave($"{SupabaseProject.Url}/auth/v1/authorize?provider=google&redirect_to={Uri.EscapeDataString(home)}"
            + $"&code_challenge={GetChallenge(secret)}&code_challenge_method=s256&prompt=select_account", secret, note);
#endif
    }

    // Call once at the start. The answer is null unless the page was opened by Google.
    public IEnumerator Return(Action<SignInResult> onReturned)
    {
        SignInResult result = null;
#if UNITY_WEBGL && !UNITY_EDITOR
        string secret = BFAccount_TakeSecret();
        if (secret.Length > 0)
        {
            string code = LobbyLink.ReadParameter(Application.absoluteURL, "code=");
            result = new SignInResult { Note = BFAccount_TakeNote() };
            BFAccount_CleanAddress();
            if (code.Length > 0)
                yield return Fetch("pkce", new CodeRequest { auth_code = code, code_verifier = secret });
            result.IsSignedIn = IsSignedIn;
        }
#endif
        onReturned(result);
        yield break;
    }

    // Answers with the key for the server, or null if the person has to sign in again. Keys only
    // last an hour and are renewed in time.
    public IEnumerator GetToken(Action<string> onToken)
    {
        if (_session != null && Now > _session.ends - SecondsToSpare)
            yield return Fetch("refresh_token", new RefreshRequest { refresh_token = _session.refresh_token });
        onToken(_session != null && Now < _session.ends ? _session.access_token : null);
    }

    public void SignOut() => Keep(null);

    private IEnumerator Fetch(string kind, object request)
    {
        using var web = new WebCall("POST", $"auth/v1/token?grant_type={kind}", Encoding.UTF8.GetBytes(JsonUtility.ToJson(request)), "application/json");
        yield return web.Send(null);
        if (web.IsDone)
            Keep(Parse(web.Text));
        // Without a connection the person stays signed in, but a refused key is over.
        else if (web.IsRefused)
            Keep(null);
    }

    private static Session Parse(string text)
    {
        try
        {
            Session session = JsonUtility.FromJson<Session>(text);
            if (session == null || session.access_token.Length == 0 || session.user.id.Length == 0)
                return null;
            if (session.ends == 0)
                session.ends = Now + session.expires_in;
            return session;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private void Keep(Session session)
    {
        _session = session;
        if (session == null)
            PlayerPrefs.DeleteKey(SessionKey);
        else
            PlayerPrefs.SetString(SessionKey, JsonUtility.ToJson(session));
        PlayerPrefs.Save();
    }

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    private static string CreateSecret()
    {
        var bytes = new byte[48];
        using (var random = RandomNumberGenerator.Create())
            random.GetBytes(bytes);
        return ToAddress(bytes);
    }

    public static string GetChallenge(string secret)
    {
        using var sha = SHA256.Create();
        return ToAddress(sha.ComputeHash(Encoding.ASCII.GetBytes(secret)));
    }

    private static string ToAddress(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

public sealed class SignInResult
{
    public bool IsSignedIn;
    public string Note = string.Empty;
}
