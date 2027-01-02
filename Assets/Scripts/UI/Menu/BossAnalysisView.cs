using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The chances against a boss for every rank. The fights are simulated a few at a time between
// two frames, so the menu stays usable; the bars get more precise while the players look.
public sealed class BossAnalysisView : UiView
{
    private const float SecondsPerFrame = 0.015f;

    // The simulation knows how to share out the loot for the groups of the original game.
    private const int MostHeroes = 4;

    private readonly Func<SimulationCards> _getCards;
    private readonly Func<IReadOnlyList<PartyMember>> _getMembers;
    private readonly Func<int?> _getRank;
    private readonly Func<BossData, IReadOnlyCollection<CardData>> _getItems;
    private readonly Label _summary;
    private readonly ChanceTable _table = new ChanceTable();
    private IVisualElementScheduledItem _work;
    private BossAnalysis _analysis;
    private BossData _boss;
    private string _group;

    public BossAnalysisView(VisualElement root, Func<SimulationCards> getCards, Func<IReadOnlyList<PartyMember>> getMembers, Func<int?> getRank,
        Func<BossData, IReadOnlyCollection<CardData>> getItems)
    {
        _getCards = getCards;
        _getMembers = getMembers;
        _getRank = getRank;
        _getItems = getItems;
        _summary = root.Q<Label>("analysis-text");
        VisualElement place = root.Q("analysis-ranks");
        place.Clear();
        place.Add(_table);
        Bind(() => { }, Stop);
    }

    public void Show(BossData boss, Difficulty difficulty)
    {
        Stop();
        _boss = boss;
        (HeroType, ClassType)[] party = _getMembers().Where(member => member.HasCards).Select(member => (member.hero, member.heroClass)).ToArray();
        bool isKnown = party.Length >= 2 && party.Length <= MostHeroes;
        _group = isKnown ? Texts.Get("Eure Helden") : Texts.Get("Beliebige Gruppen mit 2 Helden");
        _analysis = new BossAnalysis(_getCards(), new AnalysisSetup { Boss = boss, Difficulty = difficulty, Party = isKnown ? party : null, Items = _getItems(boss) });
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

    private void ShowResults()
    {
        int? ownRank = _getRank();
        _table.Show(_analysis, ownRank);
        _summary.text = Describe(ownRank);
    }

    private string Describe(int? ownRank)
    {
        if (_analysis.Ranks.Any(rank => rank.Fights < ChanceTable.FirstFights))
            return Texts.Format($"{_group} kämpfen zur Probe …");

        string text = _analysis.EasiestStart is int start
            ? Texts.Format($"{_group} gewinnen ab Rang {start} mindestens jeden zweiten Kampf.")
            : Texts.Format($"{_group} gewinnen auf keinem Rang jeden zweiten Kampf.");
        if (ownRank is int own && own < _analysis.Ranks.Count)
            text += Texts.Format($" Mit eurem Rang {own}: {ChanceTable.GetName(_analysis.Ranks[own].Verdict).ToLowerInvariant()}.");
        // Without a group: the rank of heroes who defeated every boss before this one.
        int shown = Math.Min(ownRank ?? Math.Max(0, _boss.rank - 1), _analysis.Ranks.Count - 1);
        return text + " " + ChanceTable.DescribeRounds(_analysis.Ranks[shown].AverageRounds, shown);
    }
}
