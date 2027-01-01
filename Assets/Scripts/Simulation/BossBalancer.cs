using System;
using System.Diagnostics;

// Finds the health with which a group wins about as often as wanted. It halves the range again
// and again, so a handful of steps is enough. Works in small pieces like BossAnalysis.
public sealed class BossBalancer
{
    public const int LeastHealth = 10;
    public const int MostHealth = 250;
    private const int FightsPerStep = 40;

    private readonly SimulationCards _cards;
    private readonly AnalysisSetup _setup;
    private readonly BossData _boss;
    private readonly int _rank;
    private readonly float _goal;
    private int _low = LeastHealth;
    private int _high = MostHealth;
    private int _tested;
    private int _fights;
    private int _wins;
    private float _bestDistance = float.MaxValue;

    // The best health so far and how often the heroes win with it.
    public int Health { get; private set; }
    public float WinRate { get; private set; }
    public bool IsComplete { get; private set; }
    public float Progress => IsComplete ? 1 : Math.Min(0.95f, 1 - (float)(Math.Log(Math.Max(1, _high - _low)) / Math.Log(MostHealth - LeastHealth)));

    // False if even the lowest or highest health is not enough.
    public bool IsReached => _bestDistance < 0.12f;

    // Works on a copy: the boss itself stays as it is. The goal is a share of won fights from 0 to 1.
    public BossBalancer(SimulationCards cards, AnalysisSetup setup, int rank, float goal)
    {
        _cards = cards;
        _boss = BossFormat.Read(BossFormat.Write(setup.Boss));
        _boss.name = setup.Boss.name;
        _setup = setup.With(_boss);
        _rank = rank;
        _goal = goal;
        Health = setup.Boss.maxHP;
        _tested = Math.Max(LeastHealth, Math.Min(MostHealth, setup.Boss.maxHP));
    }

    public void Run(float seconds)
    {
        var watch = Stopwatch.StartNew();
        while (!IsComplete && watch.Elapsed.TotalSeconds < seconds)
            PlayNext();
    }

    private void PlayNext()
    {
        _boss.maxHP = _tested;
        _wins += BossAnalysis.Play(_cards, _setup, _rank, _fights, 1).IsVictory ? 1 : 0;
        if (++_fights < FightsPerStep)
            return;

        float rate = (float)_wins / _fights;
        float distance = Math.Abs(rate - _goal);
        if (distance < _bestDistance)
        {
            _bestDistance = distance;
            Health = _tested;
            WinRate = rate;
        }
        // More health, fewer victories.
        if (rate > _goal)
            _low = _tested + 1;
        else
            _high = _tested - 1;
        _tested = (_low + _high) / 2;
        _fights = 0;
        _wins = 0;
        IsComplete = _low > _high || distance < 0.03f;
    }
}
