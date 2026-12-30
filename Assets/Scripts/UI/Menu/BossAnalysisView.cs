using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The chances against a boss for every rank. The fights are simulated a few at a time between
// two frames, so the menu stays usable; the bars get more precise while the players look.
public sealed class BossAnalysisView : UiView
{
    private const float SecondsPerFrame = 0.015f;

    // Fewer fights per rank say too little.
    private const int FirstFights = 10;

    // The simulation knows how to share out the loot for the groups of the original game.
    private const int MostHeroes = 4;

    private sealed class Row
    {
        public VisualElement Root;
        public VisualElement Bar;
        public Label Chance;
        public Label Verdict;
    }

    private readonly Func<SimulationCards> _getCards;
    private readonly Func<IReadOnlyList<PartyMember>> _getMembers;
    private readonly Func<int?> _getRank;
    private readonly Label _summary;
    private readonly VisualElement _table;
    private readonly List<Row> _rows = new List<Row>();
    private IVisualElementScheduledItem _work;
    private BossAnalysis _analysis;
    private string _group;

    public BossAnalysisView(VisualElement root, Func<SimulationCards> getCards, Func<IReadOnlyList<PartyMember>> getMembers, Func<int?> getRank)
    {
        _getCards = getCards;
        _getMembers = getMembers;
        _getRank = getRank;
        _summary = root.Q<Label>("analysis-text");
        _table = root.Q("analysis-ranks");
        _table.Clear();
        for (int rank = 0; rank <= HeroGroup.MaxRank; rank++)
            AddRow(rank);
        Bind(() => { }, Stop);
    }

    public void Show(BossData boss, Difficulty difficulty)
    {
        Stop();
        (HeroType, ClassType)[] party = _getMembers().Where(member => member.HasCards).Select(member => (member.hero, member.heroClass)).ToArray();
        bool isKnown = party.Length >= 2 && party.Length <= MostHeroes;
        _group = isKnown ? "Eure Helden" : "Beliebige Gruppen mit 2 Helden";
        _analysis = new BossAnalysis(_getCards(), new AnalysisSetup { Boss = boss, Difficulty = difficulty, Party = isKnown ? party : null });
        ShowResults();
        _work = _table.schedule.Execute(Continue).Every(0);
    }

    public void Stop()
    {
        _work?.Pause();
        _work = null;
    }

    private void Continue()
    {
        _analysis.Run(SecondsPerFrame);
        ShowResults();
        if (_analysis.IsComplete)
            Stop();
    }

    private void AddRow(int rank)
    {
        var row = new Row { Root = new VisualElement(), Bar = new VisualElement(), Chance = new Label(), Verdict = new Label() };
        row.Root.AddToClassList("analysis-row");

        var name = new Label($"Rang {rank}");
        name.AddToClassList("analysis-rank");
        var track = new VisualElement();
        track.AddToClassList("analysis-track");
        row.Bar.AddToClassList("analysis-bar");
        row.Chance.AddToClassList("analysis-chance");
        row.Verdict.AddToClassList("analysis-verdict");

        track.Add(row.Bar);
        row.Root.Add(name);
        row.Root.Add(track);
        row.Root.Add(row.Chance);
        row.Root.Add(row.Verdict);
        _table.Add(row.Root);
        _rows.Add(row);
    }

    private void ShowResults()
    {
        int? ownRank = _getRank();
        for (int i = 0; i < _rows.Count; i++)
        {
            RankResult result = _analysis.Ranks[i];
            bool isReady = result.Fights >= FirstFights;
            _rows[i].Root.EnableInClassList("analysis-row--own", i == ownRank);
            _rows[i].Bar.style.width = Length.Percent(isReady ? result.WinRate * 100 : 0);
            _rows[i].Chance.text = isReady ? $"{result.WinRate * 100:F0} %" : "…";
            _rows[i].Verdict.text = isReady ? GetName(result.Verdict) : string.Empty;
        }
        _summary.text = Describe(ownRank);
    }

    private string Describe(int? ownRank)
    {
        if (_analysis.Ranks.Any(rank => rank.Fights < FirstFights))
            return $"{_group} kämpfen zur Probe …";

        string text = _analysis.EasiestStart is int start
            ? $"{_group} gewinnen ab Rang {start} mindestens jeden zweiten Kampf."
            : $"{_group} gewinnen auf keinem Rang jeden zweiten Kampf.";
        if (ownRank is int own && own < _analysis.Ranks.Count)
            text += $" Mit eurem Rang {own}: {GetName(_analysis.Ranks[own].Verdict).ToLowerInvariant()}.";
        return text;
    }

    private static string GetName(BossVerdict verdict)
    {
        switch (verdict)
        {
            case BossVerdict.Hopeless: return "Kaum machbar";
            case BossVerdict.VeryHard: return "Sehr schwer";
            case BossVerdict.Challenging: return "Fordernd";
            case BossVerdict.Doable: return "Gut machbar";
            default: return "Leicht";
        }
    }
}
