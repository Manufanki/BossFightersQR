using System;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

// The lobby this device is in. It stays connected while the scenes change between menu and fight.
public sealed class LobbyRunner : MonoBehaviour
{
    private static LobbyRunner _instance;
    private static bool _isInvitationRead;
    private string _shownCode = string.Empty;

    public static OnlineLobby Current { get; private set; }

    // The fight this device has already opened. The players may return to the lobby during a fight
    // without being sent back immediately.
    public static int OpenedFight { get; set; }

    // Tests replace it. Null if no server is set up.
    public static ILobbyService Service { get; set; }

    private void Update()
    {
        Current?.Update(Time.realtimeSinceStartup);
        if (Current != null && Current.Code != _shownCode)
            LobbyLink.ShowInAddress(_shownCode = Current.Code);
    }

    public static OnlineLobby Found(HeroGroup group) => Enter(OnlineLobby.Found(GetService(), group));
    public static OnlineLobby Join(string code) => Enter(OnlineLobby.Join(GetService(), code));
    public static bool IsAvailable => Service != null || OnlineServer.IsSetUp;

    public static void Leave()
    {
        Current = null;
        LobbyLink.ShowInAddress(string.Empty);
    }

    // The code in the link that opened the game, once.
    public static string TakeInvitation()
    {
        if (_isInvitationRead)
            return string.Empty;

        _isInvitationRead = true;
        return LobbyLink.ReadCode(Application.absoluteURL);
    }

    private static OnlineLobby Enter(OnlineLobby lobby)
    {
        OpenedFight = 0;
        if (_instance != null)
            _instance._shownCode = string.Empty;
        return Current = lobby;
    }

    private static ILobbyService GetService()
    {
        if (_instance == null)
        {
            _instance = new GameObject(nameof(LobbyRunner)).AddComponent<LobbyRunner>();
            DontDestroyOnLoad(_instance.gameObject);
        }
        return Service ?? new OnlineServer(_instance);
    }

    // Static fields survive entering Play Mode without a domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        _instance = null;
        _isInvitationRead = false;
        Current = null;
        Service = null;
        OpenedFight = 0;
    }
}

// The link to a lobby: the address of the game with the code of the lobby.
public static class LobbyLink
{
    private const string Parameter = "lobby=";

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int BFLobby_Share(string text, string link);
    [DllImport("__Internal")] private static extern void BFLobby_ShowInAddress(string code);
#endif

    public static string ReadCode(string address) => OnlineLobby.CleanCode(ReadParameter(address, Parameter));

    internal static string ReadParameter(string address, string parameter)
    {
        int query = (address ?? string.Empty).IndexOf('?');
        return query < 0 ? string.Empty : Uri.UnescapeDataString(address.Substring(query + 1).Split('#')[0].Split('&')
            .FirstOrDefault(part => part.StartsWith(parameter, StringComparison.Ordinal))?.Substring(parameter.Length) ?? string.Empty);
    }

    public static string Create(string address, string code) => $"{(address ?? string.Empty).Split('?', '#')[0]}?{Parameter}{code}";

    // Phones open their own window for sharing; everywhere else the link is copied. Returns whether
    // it has been copied.
    public static bool Share(string code)
    {
        string link = Create(Application.absoluteURL, code);
#if UNITY_WEBGL && !UNITY_EDITOR
        return BFLobby_Share($"Spiel mit bei Boss Fighters! Code: {code}", link) == 0;
#else
        GUIUtility.systemCopyBuffer = link;
        return true;
#endif
    }

    // So a player who reloads the page is back in the lobby.
    public static void ShowInAddress(string code)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        BFLobby_ShowInAddress(code);
#endif
    }
}
