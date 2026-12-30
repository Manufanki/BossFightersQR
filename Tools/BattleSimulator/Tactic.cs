// How a group plays. The weights say how much one point is worth compared to one damage.
public sealed class Tactic
{
    public string Name;
    public float Attack;
    public float Protection;
    public float Healing;

    // Protection that helps always comes before everything else.
    public bool ProtectsFirst;

    // Every tactic prevents a defeat it can see coming: an attack or poison that would kill a hero.
    public static readonly Tactic Defensive = new Tactic { Name = "defensiv", Attack = 0.8f, Protection = 1.4f, Healing = 1f, ProtectsFirst = true };
    public static readonly Tactic Balanced = new Tactic { Name = "ausgewogen", Attack = 1f, Protection = 0.9f, Healing = 0.7f };
    public static readonly Tactic Aggressive = new Tactic { Name = "aggressiv", Attack = 1.2f, Protection = 0.3f, Healing = 0.3f };

    public static readonly Tactic[] All = { Defensive, Balanced, Aggressive };
}
