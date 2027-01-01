using System;
using System.Collections.Generic;
using System.Linq;

// Lobbies in memory, with answers that come late, as on the internet. Also used by Tools/BattleSimulator.
public sealed class FakeLobbyServer
{
    private readonly Dictionary<string, List<LobbyEntry>> _logs = new Dictionary<string, List<LobbyEntry>>();
    private readonly List<(int Time, Action Answer)> _answers = new List<(int, Action)>();
    private readonly Random _random;
    private readonly int _longestDelay;
    private int _time;

    // Some answers get lost, although the server has done what it was asked.
    public int LostAnswersPerCent { get; set; }
    public bool IsDown { get; set; }

    public FakeLobbyServer(int seed = 1, int longestDelay = 0)
    {
        _random = new Random(seed);
        _longestDelay = longestDelay;
    }

    public ILobbyService Connect(string member) => new Connection(this, member);
    public List<LobbyEntry> GetLog(string code) => _logs[code];

    // Delivers the answers that are due.
    public void Step()
    {
        _time++;
        foreach ((int Time, Action Answer) answer in _answers.Where(answer => answer.Time <= _time).ToArray())
        {
            _answers.Remove(answer);
            answer.Answer();
        }
    }

    private void Reply(Action<LobbyReply> onReply, Func<LobbyReply> handle)
    {
        LobbyReply reply = IsDown ? new LobbyReply { error = LobbyErrors.NoConnection } : handle();
        if (_random.Next(100) < LostAnswersPerCent)
            reply = new LobbyReply { error = LobbyErrors.NoConnection };
        _answers.Add((_time + _random.Next(0, _longestDelay + 1), () => onReply(reply)));
    }

    private LobbyReply Answer(string code, string member, int after) => _logs.TryGetValue(code, out List<LobbyEntry> log)
        ? new LobbyReply { code = code, member = member, entries = log.Where(entry => entry.index > after).ToList() }
        : new LobbyReply { error = LobbyErrors.UnknownCode };

    private void Add(string code, string member, string kind, string data)
    {
        if (_logs.TryGetValue(code, out List<LobbyEntry> log))
            log.Add(new LobbyEntry { index = log.Count + 1, sender = member, kind = kind, data = data });
    }

    private sealed class Connection : ILobbyService
    {
        private readonly FakeLobbyServer _server;
        private readonly string _member;

        public Connection(FakeLobbyServer server, string member)
        {
            _server = server;
            _member = member;
        }

        public void Create(string kind, string data, Action<LobbyReply> onReply) => _server.Reply(onReply, () =>
        {
            string code = $"CODE{_server._logs.Count + 1}";
            _server._logs[code] = new List<LobbyEntry>();
            _server.Add(code, _member, kind, data);
            return _server.Answer(code, _member, 0);
        });

        public void Send(string code, string kind, string data, int after, Action<LobbyReply> onReply) => _server.Reply(onReply, () =>
        {
            _server.Add(code, _member, kind, data);
            return _server.Answer(code, _member, after);
        });

        public void Read(string code, int after, Action<LobbyReply> onReply) => _server.Reply(onReply, () => _server.Answer(code, _member, after));
    }
}
