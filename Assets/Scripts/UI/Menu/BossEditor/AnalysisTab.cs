using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Chances against the boss, what would change them, and everything that is still wrong with it.
public sealed class AnalysisTab : EditorTab
{
    private const float SecondsPerFrame = 0.015f;
    [TextSource] private static readonly (string Name, float Goal)[] Goals = { ("Leicht", 0.75f), ("Fordernd", 0.5f), ("Schwer", 0.3f) };
    [TextSource] private static readonly (string Name, HeroTactic Tactic)[] Tactics = { ("Normal", HeroTactic.Balanced), ("Angriff", HeroTactic.Aggressive), ("Vorsicht", HeroTactic.Defensive) };

    private readonly Func<SimulationCards> _getCards;
    private readonly Func<IReadOnlyList<PartyMember>> _getMembers;
    private readonly Action<BossProblem> _onJump;
    private readonly ChanceTable _table = new ChanceTable { name = "editor-chances" };
    private AnalysisSetup _setup = new AnalysisSetup();
    private bool _usesOwnGroup;
    private BossAnalysis _analysis;
    private BossAnalysis _before;
    private BossBalancer _balancer;
    private IVisualElementScheduledItem _work;
    private Label _summary;
    private Label _balance;
    private int _goal = 1;
    private int _goalRank = -1;

    // What the sliders add, until somebody takes it over.
    private float _health = 1;
    private int _attacks;
    private int _shields;
    private int _enrage;
    private BossData _trial;

    public override string Title => Texts.Get("Analyse");
    public override string Name => "analysis";
    public override bool HasList => false;
    public override bool HasPreview => false;
    public override BossArea? Area => null;

    public AnalysisTab(EditorTools tools, Func<SimulationCards> getCards, Func<IReadOnlyList<PartyMember>> getMembers, Action<BossProblem> onJump) : base(tools)
    {
        _getCards = getCards;
        _getMembers = getMembers;
        _onJump = onJump;
    }

    private (HeroType, ClassType)[] OwnGroup => _getMembers().Where(member => member.HasCards).Select(member => (member.hero, member.heroClass)).ToArray();

    public override void BuildForm(VisualElement form)
    {
        Stop();
        if (_goalRank < 0)
            _goalRank = Mathf.Max(0, Boss.rank - 1);
        List<BossProblem> problems = BossCheck.Run(Boss);
        VisualElement check = EditorParts.Panel(form, Texts.Get("Prüfung"), problems.Count == 0 ? Texts.Get("Alles vollständig. Der Boss ist bereit für den Kampf.") : Texts.Get("Das fehlt noch. Ein Tipp führt zur Stelle."));
        check.name = "editor-check";
        foreach (BossProblem problem in problems)
            EditorParts.Button(check, problem.Text, "ed-problem-button", () => _onJump(problem), "editor-problem");
        if (problems.Count > 0)
            return;

        VisualElement who = EditorParts.Panel(form, Texts.Get("Wer kämpft?"));
        (HeroType, ClassType)[] own = OwnGroup;
        bool hasOwn = own.Length >= 2 && own.Length <= 4;
        _usesOwnGroup &= hasOwn;
        string[] groups = { Texts.Get("2 Helden"), Texts.Get("3 Helden"), Texts.Get("4 Helden"), Texts.Get("Eure Gruppe") };
        EditorParts.Options(who, Texts.Get("Gruppe"), groups.Take(hasOwn ? 4 : 3).ToArray(), _usesOwnGroup ? 3 : _setup.Heroes - 2, chosen =>
        {
            _usesOwnGroup = chosen == 3;
            _setup.Heroes = _usesOwnGroup ? _setup.Heroes : chosen + 2;
            Restart(false);
        });
        EditorParts.Options(who, Texts.Get("Schwierigkeitsgrad"), new[] { "1", "2", "3", "4" }, (int)_setup.Difficulty, chosen =>
        {
            _setup.Difficulty = (Difficulty)chosen;
            Restart(false);
        });
        EditorParts.Options(who, Texts.Get("Spielweise"), Tactics.Select(tactic => Texts.In("Spielweise", tactic.Name)).ToArray(), Array.FindIndex(Tactics, tactic => tactic.Tactic == _setup.Tactic), chosen =>
        {
            _setup.Tactic = Tactics[chosen].Tactic;
            Restart(false);
        });

        VisualElement chances = EditorParts.Panel(form, Texts.Get("Siegchancen je Rang"));
        _summary = EditorParts.Text(chances, "ed-hint", string.Empty);
        chances.Add(_table);

        VisualElement change = EditorParts.Panel(form, Texts.Get("Was wäre, wenn?"), Texts.Get("Die Regler ändern den Boss erst mit „Übernehmen“. Der graue Balken zeigt die Chance davor."));
        EditorParts.Slider(change, Texts.Get("Leben"), _health, 0.5f, 2, value => $"{Mathf.Max(1, Mathf.RoundToInt(Boss.maxHP * value))}", value => Change(() => _health = value));
        EditorParts.Slider(change, Texts.Get("Angriffe"), _attacks, -5, 5, Sign, value => Change(() => _attacks = Mathf.RoundToInt(value)));
        EditorParts.Slider(change, Texts.Get("Schilde"), _shields, -5, 5, Sign, value => Change(() => _shields = Mathf.RoundToInt(value)));
        if (Boss.enrageRound > 0)
            EditorParts.Slider(change, Texts.Get("Wut"), _enrage, -4, 4, value => Texts.Format($"Runde {Mathf.Max(1, Boss.enrageRound + Mathf.RoundToInt(value))}"), value => Change(() => _enrage = Mathf.RoundToInt(value)));
        EditorParts.Button(change, Texts.Get("Übernehmen"), "ed-button", TakeOver, "take-over-button");

        VisualElement goal = EditorParts.Panel(form, Texts.Get("Auf ein Ziel einstellen"), Texts.Get("Das Spiel sucht mit Probekämpfen die passenden Leben."));
        EditorParts.Options(goal, Texts.Get("Ziel"), Goals.Select(entry => $"{Texts.Get(entry.Name)}\n{entry.Goal * 100:F0} %").ToArray(), _goal, chosen => _goal = chosen);
        EditorParts.Number(goal, Texts.Get("Für Gruppen mit Rang"), _goalRank, 0, HeroGroup.MaxRank, true, rank => _goalRank = (int)rank);
        EditorParts.Button(goal, Texts.Get("Einstellen"), "ed-button", StartBalancing, "balance-button");
        _balance = EditorParts.Text(goal, "ed-hint", string.Empty);

        Restart(false);
        _work = _table.schedule.Execute(Continue).Every(0);
    }

    private static string Sign(float value) => Mathf.RoundToInt(value).ToString("+0;-0;0");

    private void Change(Action apply)
    {
        apply();
        Restart(true);
    }

    private void Restart(bool comparesWithBefore)
    {
        _setup.Party = _usesOwnGroup ? OwnGroup : null;
        if (!comparesWithBefore)
            _before = null;
        else if (_before == null && _analysis != null)
            _before = _analysis;
        if (_trial != null)
            UnityEngine.Object.Destroy(_trial);
        _trial = UnityEngine.Object.Instantiate(Boss);
        ApplySliders(_trial);
        _analysis = new BossAnalysis(_getCards(), _setup.With(_trial));
        ShowResults();
    }

    private void ApplySliders(BossData boss)
    {
        boss.maxHP = Mathf.Max(1, Mathf.RoundToInt(boss.maxHP * _health));
        if (boss.enrageRound > 0)
            boss.enrageRound = Mathf.Max(1, boss.enrageRound + _enrage);
        BossBalancer.RaiseAttacks(boss, _attacks);
        boss.initialShields = Raise(boss.initialShields);
        foreach (BossFormData form in boss.forms)
            form.shields = Raise(form.shields);
    }

    // No shield stays no shield.
    private BossShieldSet Raise(BossShieldSet shields)
    {
        int Change(int value) => value > 0 ? Mathf.Max(1, value + _shields) : value;
        return new BossShieldSet { melee = Change(shields.melee), ranged = Change(shields.ranged), magic = Change(shields.magic) };
    }

    private void TakeOver()
    {
        ApplySliders(Boss);
        ResetSliders();
        Draft.Touch();
        Tools.Refresh();
    }

    private void ResetSliders()
    {
        _health = 1;
        _attacks = _shields = _enrage = 0;
    }

    private void StartBalancing()
    {
        ResetSliders();
        _balancer = new BossBalancer(_getCards(), _setup.With(Boss), _goalRank, Goals[_goal].Goal);
    }

    private void Continue()
    {
        if (_balancer != null)
        {
            Balance();
            return;
        }
        if (_analysis.IsComplete)
            return;
        _analysis.Run(SecondsPerFrame);
        ShowResults();
    }

    private void Balance()
    {
        _balancer.Run(SecondsPerFrame);
        _balance.text = Texts.Format($"Probekämpfe laufen: {_balancer.Progress * 100:F0} %");
        if (!_balancer.IsComplete)
            return;

        BossBalancer done = _balancer;
        _balancer = null;
        Boss.maxHP = done.Health;
        Draft.Touch();
        Tools.Refresh();
        _balance.text = done.IsReached
            ? Texts.Format($"Fertig: {done.Health} Leben. Gruppen mit Rang {_goalRank} gewinnen etwa {done.WinRate * 100:F0} % der Kämpfe.")
            : Texts.Format($"Nur über die Leben geht es nicht ganz: Mit {done.Health} Leben gewinnen sie {done.WinRate * 100:F0} %. Ändere auch Angriffe oder Schilde.");
        _balance.text += " " + ChanceTable.DescribeRounds(done.AverageRounds);
        if (done.AverageRounds >= ChanceTable.LongFight)
            _balance.text += " " + Texts.Get("Das ist lang. Mit stärkeren Angriffen und weniger Leben geht es schneller.");
    }

    private void ShowResults()
    {
        _table.Show(_analysis, _goalRank, _before);
        _summary.text = _analysis.Ranks.Any(rank => rank.Fights < ChanceTable.FirstFights) ? Texts.Get("Die Helden kämpfen zur Probe …")
            : _analysis.EasiestStart is int start ? Texts.Format($"Ab Rang {start} gewinnen die Helden mindestens jeden zweiten Kampf.")
            : Texts.Get("Auf keinem Rang gewinnen die Helden jeden zweiten Kampf.");
        if (_analysis.Ranks[_goalRank].Fights >= ChanceTable.FirstFights)
            _summary.text += " " + ChanceTable.DescribeRounds(_analysis.Ranks[_goalRank].AverageRounds, _goalRank);
    }

    private void Stop()
    {
        _work?.Pause();
        _work = null;
        _balancer = null;
    }

    public override void Leave()
    {
        Stop();
        ResetSliders();
        _before = null;
        if (_trial != null)
            UnityEngine.Object.Destroy(_trial);
    }
}
