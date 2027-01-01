using System;
using System.Collections.Generic;

// One line in the log of a lobby. The server only numbers the lines; what they mean is decided by
// LobbyState, the same way on every device. The fields are named like the columns of the server.
[Serializable]
public class LobbyEntry
{
    public int index;
    public string sender = string.Empty;
    public string kind = string.Empty;
    public string data = string.Empty;
}

public static class LobbyEntryKind
{
    public const string Group = "group";
    public const string Details = "details";
    public const string Hero = "hero";
    public const string Remove = "remove";
    public const string Claim = "claim";
    public const string Start = "start";
    public const string Move = "move";
    public const string Finish = "finish";
}

// Name and rank of the group, with Details.
[Serializable]
public class LobbyDetails
{
    public string name = string.Empty;
    public int rank;
}

// The seat to leave or to take over, with Remove and Claim.
[Serializable]
public class LobbySeat
{
    public int seat;
}

[Serializable]
public class LobbyFightStart
{
    public string boss = string.Empty;
    public int bossRank;
    public string campaign = string.Empty;
    public Difficulty difficulty;
    public int seed;
    public bool onlyNecessaryMessages;
}

[Serializable]
public class LobbyFightEnd
{
    public int fight;
    public bool isVictory;
}

// The answer of the server to every request.
[Serializable]
public class LobbyReply
{
    // Empty, or LobbyErrors.
    public string error = string.Empty;
    public string code = string.Empty;

    // The public id of this device in all lobbies.
    public string member = string.Empty;
    public List<LobbyEntry> entries = new List<LobbyEntry>();
}

public static class LobbyErrors
{
    public const string NoConnection = "offline";
    public const string UnknownCode = "unknown";
    public const string Refused = "refused";
}

// Stores the logs of the lobbies. Every request answers with all lines after the given one.
public interface ILobbyService
{
    void Create(string kind, string data, Action<LobbyReply> onReply);
    void Send(string code, string kind, string data, int after, Action<LobbyReply> onReply);
    void Read(string code, int after, Action<LobbyReply> onReply);
}
