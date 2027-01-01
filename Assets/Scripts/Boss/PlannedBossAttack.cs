// Runtime state for one planned boss attack. Damage/effect are copies of the BossData
// attack so Protection can reduce them without mutating the shared ScriptableObject.
public class PlannedBossAttack
{
    private readonly BossAttack _source;

    public string Name => _source.name;
    public string Description => _source.description;
    public Player Target { get; private set; }
    public int Damage { get; private set; }
    public StatusEffectType StatusEffect { get; private set; }
    public int StatusTokens => _source.statusTokens;

    public PlannedBossAttack(BossAttack source, Player target, int damage)
    {
        _source = source;
        Target = target;
        Damage = damage;
        StatusEffect = source.statusEffect;
    }

    // What the players read when the attack hits.
    public string Describe()
    {
        if (Damage <= 0)
            return Texts.Format($"{Target.DisplayName} hat den Angriff ganz abgewehrt.");

        string status = StatusEffect != StatusEffectType.None ? Texts.Format($" und erhält {GameText.GetTokens(StatusTokens, StatusEffect)}.") : ".";
        return Texts.Format($"{Target.DisplayName} erleidet {Damage} Schaden{status}");
    }

    // Protection effects reduce damage (floored at 0); at 0 the additional effect is lost too.
    public void ReduceDamage(int amount)
    {
        if (amount <= 0)
            return;

        Damage = System.Math.Max(0, Damage - amount);
        if (Damage == 0)
            StatusEffect = StatusEffectType.None;
    }

    public void Redirect(Player target) => Target = target;

    // Increases the attack damage (e.g. from a boss attack boost or hit reaction).
    public void IncreaseDamage(int amount)
    {
        if (amount <= 0)
            return;

        Damage += amount;
    }

    // Cleanse removes only the additional effect; the damage stays the same.
    public void RemoveStatusEffect()
    {
        StatusEffect = StatusEffectType.None;
    }
}
