using System.Collections.Generic;
using UnityEngine.UIElements;

// The chances of every rank as bars, used by the boss information and the boss editor.
public sealed class ChanceTable : VisualElement
{
    // Fewer fights per rank say too little.
    public const int FirstFights = 10;

    // A fight should be over before this round, won or lost.
    public const int LongFight = 7;

    private sealed class Row
    {
        public VisualElement Root;
        public VisualElement Bar;
        public VisualElement Before;
        public Label Chance;
        public Label Verdict;
        public Label Rounds;
    }

    private readonly List<Row> _rows = new List<Row>();

    public ChanceTable()
    {
        AddToClassList("analysis-ranks");
        for (int rank = 0; rank <= HeroGroup.MaxRank; rank++)
            AddRow(rank);
    }

    private void AddRow(int rank)
    {
        var row = new Row { Root = new VisualElement(), Bar = new VisualElement(), Before = new VisualElement(), Chance = new Label(), Verdict = new Label(), Rounds = new Label() };
        row.Root.AddToClassList("analysis-row");

        var name = new Label(Texts.Format($"Rang {rank}"));
        name.AddToClassList("analysis-rank");
        var track = new VisualElement();
        track.AddToClassList("analysis-track");
        row.Bar.AddToClassList("analysis-bar");
        row.Before.AddToClassList("analysis-before");
        row.Chance.AddToClassList("analysis-chance");
        row.Verdict.AddToClassList("analysis-verdict");
        row.Rounds.AddToClassList("analysis-rounds");

        track.Add(row.Bar);
        track.Add(row.Before);
        row.Root.Add(name);
        row.Root.Add(track);
        row.Root.Add(row.Chance);
        row.Root.Add(row.Rounds);
        row.Root.Add(row.Verdict);
        Add(row.Root);
        _rows.Add(row);
    }

    // The results of an earlier analysis stay visible as a thin line.
    public void Show(BossAnalysis analysis, int? ownRank, BossAnalysis before = null)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            RankResult result = analysis.Ranks[i];
            bool isReady = result.Fights >= FirstFights;
            _rows[i].Root.EnableInClassList("analysis-row--own", i == ownRank);
            _rows[i].Bar.style.width = Length.Percent(isReady ? result.WinRate * 100 : 0);
            _rows[i].Before.style.width = Length.Percent(before != null ? before.Ranks[i].WinRate * 100 : 0);
            _rows[i].Chance.text = isReady ? $"{result.WinRate * 100:F0} %" : "…";
            _rows[i].Rounds.text = isReady ? Texts.Format($"{GetNumber(result.AverageRounds)} Rd.") : string.Empty;
            _rows[i].Rounds.EnableInClassList("analysis-rounds--long", isReady && result.AverageRounds >= LongFight);
            _rows[i].Verdict.text = isReady ? GetName(result.Verdict) : string.Empty;
        }
    }

    public static string GetNumber(float rounds) => rounds.ToString("0.0", Texts.Numbers);

    public static string DescribeRounds(float rounds) => Texts.Format($"Ein Kampf dauert im Schnitt {GetNumber(rounds)} Runden.");
    public static string DescribeRounds(float rounds, int rank) => Texts.Format($"Ein Kampf mit Rang {rank} dauert im Schnitt {GetNumber(rounds)} Runden.");

    public static string GetName(BossVerdict verdict)
    {
        switch (verdict)
        {
            case BossVerdict.Hopeless: return Texts.Get("Kaum machbar");
            case BossVerdict.VeryHard: return Texts.Get("Sehr schwer");
            case BossVerdict.Challenging: return Texts.Get("Fordernd");
            case BossVerdict.Doable: return Texts.Get("Gut machbar");
            default: return Texts.Get("Leicht");
        }
    }
}
