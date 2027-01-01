using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// This device in a lobby: sends what the players do and asks regularly for what the others did.
// Nothing gets lost if a phone sleeps for a while, because the server keeps the whole log.
public sealed class OnlineLobby
{
    // Seconds between two questions while the others play, and after a while without news.
    public const float ShortInterval = 1f;
    public const float LongInterval = 4f;
    private const float QuietAfter = 120f;

    private readonly ILobbyService _service;
    private readonly Queue<(string Kind, string Data)> _outbox = new Queue<(string, string)>();
    private bool _isWaiting;
    private float _nextRequest;
    private float _lastNews;
    private float _now;

    public string Code { get; private set; }
    public string Member { get; private set; } = string.Empty;
    public LobbyState State { get; } = new LobbyState();
    public int LastIndex { get; private set; }

    // False until the log has been read for the first time.
    public bool IsOpen => LastIndex > 0;
    public bool IsSending => _outbox.Count > 0;

    // Empty, or LobbyErrors.
    public string Error { get; private set; } = string.Empty;

    public event Action OnChanged;

    private OnlineLobby(ILobbyService service, string code)
    {
        _service = service;
        Code = code;
    }

    public static OnlineLobby Join(ILobbyService service, string code) => new OnlineLobby(service, CleanCode(code));

    // The heroes of the group come along. Until their players join, nobody plays them.
    public static OnlineLobby Found(ILobbyService service, HeroGroup group)
    {
        var lobby = new OnlineLobby(service, string.Empty);
        lobby._outbox.Enqueue((LobbyEntryKind.Group, JsonUtility.ToJson(group)));
        return lobby;
    }

    // Players type codes in many ways.
    public static string CleanCode(string code) => new string((code ?? string.Empty).ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

    public bool IsMine(int seat) => Member.Length > 0 && State.IsPlayedBy(seat, Member);

    public void Send(string kind, object data)
    {
        _outbox.Enqueue((kind, JsonUtility.ToJson(data)));
        _nextRequest = 0;
    }

    // Call every frame.
    public void Update(float now)
    {
        _now = now;
        if (_isWaiting || now < _nextRequest || Error == LobbyErrors.UnknownCode || Code.Length == 0 && _outbox.Count == 0)
            return;

        _isWaiting = true;
        if (_outbox.Count == 0)
            _service.Read(Code, LastIndex, HandleReply);
        else if (Code.Length == 0)
            _service.Create(_outbox.Peek().Kind, _outbox.Peek().Data, reply => HandleSent(reply));
        else
            _service.Send(Code, _outbox.Peek().Kind, _outbox.Peek().Data, LastIndex, reply => HandleSent(reply));
    }

    // Without an answer the line is sent again. Should it have arrived after all, the second one
    // changes nothing.
    private void HandleSent(LobbyReply reply)
    {
        if (string.IsNullOrEmpty(reply.error) || reply.error == LobbyErrors.Refused)
            _outbox.Dequeue();
        HandleReply(reply);
    }

    private void HandleReply(LobbyReply reply)
    {
        _isWaiting = false;
        string error = reply.error ?? string.Empty;
        bool hasChanged = error != Error;
        Error = error;
        if (error.Length == 0)
        {
            if (!string.IsNullOrEmpty(reply.code))
                Code = reply.code;
            Member = reply.member;
            foreach (LobbyEntry entry in reply.entries.Where(entry => entry.index > LastIndex).OrderBy(entry => entry.index))
            {
                State.Apply(entry);
                LastIndex = entry.index;
                hasChanged = true;
                _lastNews = _now;
            }
        }

        _nextRequest = error.Length == 0 && _outbox.Count > 0 ? 0 : _now + (_now - _lastNews > QuietAfter ? LongInterval : ShortInterval);
        if (hasChanged)
            OnChanged?.Invoke();
    }
}
