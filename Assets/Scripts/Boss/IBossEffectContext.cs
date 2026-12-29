// What a boss effect may use when it is prepared. All rolls happen here, once per trigger.
public interface IBossEffectContext
{
    BossController Boss { get; }
    HeroTracker Heroes { get; }

    int Evaluate(BossEffectValue value);

    // The affected player, or null if the mode addresses all heroes (or nobody is active).
    // A random hero is rolled once and shared by all effects of the same trigger.
    Player ResolveTarget(BossTargetMode mode);

    // True if the hero prevented this ability for themselves after it was announced.
    bool IsProtected(Player player);
}
