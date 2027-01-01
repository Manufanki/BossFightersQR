// The running fight as the displays see it. Online, every device draws them on its own, so they
// must not use up the random numbers of the fight.
public sealed class BossWidgetState : IBossState
{
    private readonly GameSession _session;

    public BossController Boss => _session.Boss;
    public HeroTracker Heroes => _session.Heroes;
    public Player ActiveHero => _session.CurrentPlayer;
    public int Round => _session.Round;
    public IRandom Random { get; } = new NoRandom();

    public decimal GetVariable(string variable) => Boss.GetVariable(variable);

    public BossWidgetState(GameSession session) => _session = session;

    private sealed class NoRandom : IRandom
    {
        public int Range(int minInclusive, int maxExclusive) => minInclusive;
    }
}
