// The running fight as conditions and values see it.
public interface IBossState
{
    BossController Boss { get; }
    HeroTracker Heroes { get; }

    // The hero who caused the event, or whose turn it is. May be null.
    Player ActiveHero { get; }
    int Round { get; }
    IRandom Random { get; }

    // While an ability is prepared, what its earlier effects will have changed already counts.
    decimal GetVariable(string variable);
}
