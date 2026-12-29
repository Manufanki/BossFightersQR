// The running fight as conditions and values see it.
public interface IBossState
{
    BossController Boss { get; }
    HeroTracker Heroes { get; }
    int Round { get; }
    IRandom Random { get; }
}
