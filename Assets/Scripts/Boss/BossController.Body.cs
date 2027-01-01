using System;
using System.Collections.Generic;
using System.Linq;

// The changing body of the boss: its form, its parts, the marks on its shields, its variables, and
// what it hides.
public partial class BossController
{
    private readonly List<BossPart> _parts = new List<BossPart>();
    private readonly Dictionary<ShieldType, ShieldMark> _marks = new Dictionary<ShieldType, ShieldMark>();
    private readonly SortedDictionary<string, decimal> _variables = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
    private BossPart _guard;

    // Null if the values on BossData count.
    public BossFormData Form { get; private set; }
    public string FormName => Form?.name ?? string.Empty;
    public IReadOnlyList<BossPart> Parts => _parts;
    public IReadOnlyDictionary<string, decimal> Variables => _variables;
    public BossSecret Secrets { get; private set; }

    // The hero who has something of the boss in front of them, e.g. a bomb, and what it is.
    public Player MarkedHero { get; private set; }
    public string HeroMark { get; private set; } = string.Empty;

    public event Action OnMarkedHeroChanged;
    public event Action<string> OnFormEntered;
    // Health, presence or the guard changed.
    public event Action OnPartsChanged;
    public event Action<BossPart> OnPartHit;
    public event Action<BossPart> OnPartDefeated;
    public event Action<ShieldType, ShieldMark> OnShieldMarkChanged;
    public event Action<string, decimal, decimal> OnVariableChanged;
    public event Action OnSecretsChanged;

    private void ResetBody()
    {
        Form = _data.FindForm(_data.startForm);
        _parts.Clear();
        _parts.AddRange(_data.parts.Select(part => new BossPart(part, _data.ScaleHealth(part.health, Difficulty, _players.Count))));
        _guard = null;
        _marks.Clear();
        _variables.Clear();
        foreach (BossVariableData variable in _data.variables.Where(variable => !string.IsNullOrEmpty(variable.name)))
            _variables[variable.name] = variable.Start;
        Secrets = BossSecret.None;
        MarkedHero = null;
        HeroMark = string.Empty;
    }

    // An empty name leaves every form. The shields of the new form are up immediately.
    public void EnterForm(string formName)
    {
        Form = _data.FindForm(formName);
        if (Form != null && Form.maxHP > 0)
        {
            MaxHP = _data.ScaleHealth(Form.maxHP, Difficulty, _players.Count);
            CurrentHP = MaxHP;
            OnHPChanged?.Invoke(CurrentHP, MaxHP);
        }
        RefillShields();
        OnPartsChanged?.Invoke();
        OnFormEntered?.Invoke(FormName);
    }

    public bool IsImmuneTo(DamageType type) => Form != null && Form.immuneTo.Contains(type);

    // Parts

    public BossPart GetPart(string partName) => _parts.Find(part => part.Name == partName);

    // Parts of another form are not there right now.
    public bool IsPresent(BossPart part) =>
        part != null && !part.IsDefeated && (string.IsNullOrEmpty(part.Data.form) || part.Data.form == FormName);

    public IEnumerable<BossPart> PresentParts => _parts.Where(IsPresent);

    // The guard that defends right now, or null.
    public BossPart Guard
    {
        get
        {
            if (!IsPresent(_guard))
                _guard = PresentParts.FirstOrDefault(part => part.Data.rule == BossPartRule.Guards);
            return _guard;
        }
    }

    // Another guard defends from now on, if there is one.
    public void ChangeGuard()
    {
        BossPart[] others = PresentParts.Where(part => part.Data.rule == BossPartRule.Guards && part != Guard).ToArray();
        if (others.Length == 0)
            return;

        _guard = others[_random.Range(0, others.Length)];
        OnPartsChanged?.Invoke();
    }

    public void SetPartHealth(BossPart part, int health)
    {
        bool wasPresent = IsPresent(part);
        part.SetHealth(health);
        OnPartsChanged?.Invoke();
        if (wasPresent && part.IsDefeated)
            OnPartDefeated?.Invoke(part);
    }

    // Lets a part take the damage and lowers it to what is left for the boss.
    private BossPart HitPart(ref int damage, DamageType type, DamageSource source)
    {
        BossPart part = PresentParts.FirstOrDefault(candidate => candidate.Data.rule != BossPartRule.Guards && candidate.IsWeakTo(type, source))
            ?? Guard;
        if (part == null)
            return null;

        int taken = part.IsWeakTo(type, source) ? damage : Math.Min(damage, part.Data.otherDamage);
        part.SetHealth(part.Health - taken);
        if (part.Data.rule != BossPartRule.Shares)
            damage = Math.Min(damage, part.Data.damageToBoss);
        return part;
    }

    private void ReportPartHit(BossPart part)
    {
        OnPartsChanged?.Invoke();
        OnPartHit?.Invoke(part);
        if (part.IsDefeated)
            OnPartDefeated?.Invoke(part);
    }

    // Marks on the shields

    public ShieldMark GetShieldMark(ShieldType type) => _marks.TryGetValue(type, out ShieldMark mark) ? mark : ShieldMark.None;

    public void SetShieldMark(ShieldType type, ShieldMark mark)
    {
        if (GetShieldMark(type) == mark)
            return;

        _marks[type] = mark;
        OnShieldMarkChanged?.Invoke(type, mark);
    }

    private void MarkShields(BossShieldRules rules)
    {
        foreach (ShieldType type in ShieldSet.AllTypes)
            SetShieldMark(type, ShieldMark.None);
        if (rules.marks.Count == 0)
            return;

        List<ShieldType> free = ShieldSet.AllTypes.Where(type => _shields[type] > 0).ToList();
        for (int i = 0; i < rules.markedShields && free.Count > 0; i++)
        {
            ShieldType type = free[_random.Range(0, free.Count)];
            free.Remove(type);
            SetShieldMark(type, rules.marks[_random.Range(0, rules.marks.Count)]);
        }
    }

    // Variables

    public bool IsVisibleVariable(string variable) => !string.IsNullOrEmpty(variable) && _data.FindVariable(variable)?.isHidden != true;

    public decimal GetVariable(string variable) => _variables.TryGetValue(variable ?? string.Empty, out decimal value) ? value : 0;

    // Without a definition, a variable is a whole number without limits.
    public static decimal FitVariable(BossVariableData data, decimal value)
    {
        value = BossNumber.Limit(value);
        return data != null ? data.Fit(value) : Math.Floor(value);
    }

    public void SetVariable(string variable, decimal value)
    {
        if (string.IsNullOrEmpty(variable))
            return;

        decimal before = GetVariable(variable);
        decimal now = FitVariable(_data.FindVariable(variable), value);
        if (before == now)
            return;

        _variables[variable] = now;
        OnVariableChanged?.Invoke(variable, before, now);
    }

    private void ResetRoundVariables()
    {
        foreach (BossVariableData variable in _data.variables.Where(variable => variable.reset == BossVariableReset.EveryRound))
            SetVariable(variable.name, variable.Start);
    }

    // The mark moves; only one hero has it at a time. Null takes it away.
    public void MarkHero(Player hero, string mark)
    {
        MarkedHero = hero;
        HeroMark = hero != null ? mark : string.Empty;
        OnMarkedHeroChanged?.Invoke();
    }

    // Secrets

    public void SetSecret(BossSecret secret, bool isHidden)
    {
        Secrets = isHidden ? Secrets | secret : Secrets & ~secret;
        OnSecretsChanged?.Invoke();
    }

    public bool Hides(BossSecret secret) => (Secrets & secret) != 0;
}
