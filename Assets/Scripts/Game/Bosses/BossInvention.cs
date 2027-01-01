using System.Collections.Generic;
using System.Linq;

// Invents a boss of a rank with a monster that fits, and sets its health and attacks with trial fights. Those
// take some seconds, so it works in small pieces like BossBalancer.
public sealed class BossInvention
{
    private const float Goal = 0.5f;

    // For two heroes. Larger and weaker groups need a little longer.
    private const float MostRounds = 6;

    private readonly BossBalancer _balancer;
    private bool _isDone;

    public BossData Boss { get; }
    public List<BossPicture> Pictures { get; }
    public bool IsComplete => _balancer.IsComplete;
    public float Progress => _balancer.Progress;

    // Two heroes one rank below the boss win about every second fight.
    public BossInvention(SimulationCards cards, int rank)
    {
        Boss = BossGenerator.Create(new SystemRandom(), rank, out BossIdea idea);
        Pictures = CreatePictures(Boss, idea);
        _balancer = new BossBalancer(cards, new AnalysisSetup { Boss = Boss }, rank - 1, Goal, MostRounds);
    }

    public void Run(float seconds)
    {
        _balancer.Run(seconds);
        if (!IsComplete || _isDone)
            return;
        _isDone = true;
        Boss.maxHP = _balancer.Health;
        BossBalancer.RaiseAttacks(Boss, _balancer.AttackRaise);
    }

    // A monster that fits the boss, and another look for its other state.
    public static List<BossPicture> CreatePictures(BossData boss, BossIdea idea)
    {
        MonsterLook look = MonsterMaker.Create(new SystemRandom(), idea);
        var pictures = new List<BossPicture> { new BossPicture { monster = look.Write() } };
        pictures.AddRange(boss.forms.Select(form => new BossPicture { form = form.name, monster = MonsterMaker.Change(look, form).Write() }));
        return pictures;
    }
}
