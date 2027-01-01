using System;
using System.Diagnostics;
using System.Linq;

// Finds the health with which a group wins about as often as wanted. It halves the range again
// and again, so a handful of steps is enough. Works in small pieces like BossAnalysis.
public sealed class BossBalancer
{
    public const int LeastHealth = 10;
    public const int MostHealth = 250;
    private const int FightsPerStep = 40;
    private const int MostRaises = 6;

    private readonly SimulationCards _cards;
    private readonly AnalysisSetup _setup;
    private readonly BossData _boss;
    private readonly int _rank;
    private readonly float _goal;
    private readonly float _mostRounds;
    private int _low = LeastHealth;
    private int _high = MostHealth;
    private int _tested;
    private int _fights;
    private int _wins;
    private int _rounds;
    private float _bestDistance = float.MaxValue;

    // The best health so far how often the heroes win with it, and how long the fights are.
    public int Health { get; private set; }
    public float WinRate { get; private set; }
    public float AverageRounds { get; private set; }
    public bool IsComplete { get; private set; }

    // By how much all attacks have to rise as well, so that the fights do not take too long.
    public int AttackRaise { get; private set; }

    // Never falls, also when the search starts again with stronger attacks.
    public float Progress => IsComplete ? 1 : _progress = Math.Max(_progress,
        Math.Min(0.95f, 1 - (float)(Math.Log(Math.Max(1, _high - _low)) / Math.Log(MostHealth - LeastHealth))));
    private float _progress;

    // False if even the lowest or highest health is not enough.
    public bool IsReached => _bestDistance < 0.12f;

    // Works on a copy: the boss itself stays as it is. The goal is a share of won fights from 0 to 1.
    // With a limit for the rounds the attacks rise until the fights are short enough. 0 = no limit.
    public BossBalancer(SimulationCards cards, AnalysisSetup setup, int rank, float goal, float mostRounds = 0)
    {
        _cards = cards;
        _boss = BossFormat.Read(BossFormat.Write(setup.Boss));
        _boss.name = setup.Boss.name;
        _setup = setup.With(_boss);
        _rank = rank;
        _goal = goal;
        _mostRounds = mostRounds;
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
        SimulationResult result = BossAnalysis.Play(_cards, _setup, _rank, _fights, 1);
        _wins += result.IsVictory ? 1 : 0;
        _rounds += result.Rounds;
        if (++_fights < FightsPerStep)
            return;

        float rate = (float)_wins / _fights;
        float distance = Math.Abs(rate - _goal);
        if (distance < _bestDistance)
        {
            _bestDistance = distance;
            Health = _tested;
            WinRate = rate;
            AverageRounds = (float)_rounds / _fights;
        }
        // More health, fewer victories.
        if (rate > _goal)
            _low = _tested + 1;
        else
            _high = _tested - 1;
        _tested = (_low + _high) / 2;
        _fights = 0;
        _wins = 0;
        _rounds = 0;
        if (_low <= _high && distance >= 0.03f)
            return;
        if (_mostRounds > 0 && AverageRounds > _mostRounds && AttackRaise < MostRaises && Health > LeastHealth)
            StartWithStrongerAttacks();
        else
            IsComplete = true;
    }

    // Stronger attacks need less health for the same chance.
    private void StartWithStrongerAttacks()
    {
        int raise = Math.Max(1, Math.Min(MostRaises - AttackRaise, (int)Math.Round(AverageRounds - _mostRounds)));
        AttackRaise += raise;
        RaiseAttacks(_boss, raise);
        _low = LeastHealth;
        _high = Health;
        _tested = Math.Max(LeastHealth, Health * 4 / 5);
        _bestDistance = float.MaxValue;
    }

    // Attacks that only bring a status effect stay as they are.
    public static void RaiseAttacks(BossData boss, int amount)
    {
        foreach (BossAttack attack in boss.attacks.Concat(boss.forms.SelectMany(form => form.attacks)).Where(attack => attack.maxDamage > 0))
        {
            attack.minDamage = Math.Max(0, attack.minDamage + amount);
            attack.maxDamage = Math.Max(attack.minDamage, attack.maxDamage + amount);
        }
    }
}
