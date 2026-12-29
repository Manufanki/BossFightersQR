using System;
using System.Collections.Generic;
using UnityEngine;

// Runtime state and behaviour for a boss fight, initialized from a BossData asset.
// Hero health is handled by HeroTracker; this class only tracks the boss itself and the
// attacks it plans.
public class BossController
{
    private readonly IRandom _random;
    private readonly ShieldSet _shields = new ShieldSet();
    private readonly HashSet<ShieldType> _disarmedShieldTriggers = new HashSet<ShieldType>();
    private readonly Dictionary<ShieldType, int> _poisonOnShieldBreak = new Dictionary<ShieldType, int>();
    private int _damagePerPoisonToken = 1;
    private int _nextAttackReduction;
    private BossData _data;
    private IReadOnlyList<Player> _players = new List<Player>();

    public BossData Data => _data;
    public string BossName { get; private set; }
    public int CurrentHP { get; private set; }
    public int MaxHP { get; private set; }
    public int AttackBonusDamage { get; private set; }
    public int PoisonTokens { get; private set; }

    // What the boss loses if every poison token deals its damage once.
    public int PoisonDamage => PoisonTokens * _damagePerPoisonToken;
    public List<PlannedBossAttack> PlannedAttacks { get; } = new List<PlannedBossAttack>();
    public bool IsDefeated => CurrentHP <= 0;

    public event Action<int, int> OnHPChanged;
    public event Action<int> OnPoisonTokensChanged;
    public event Action<ShieldType, int> OnShieldChanged;
    public event Action<ShieldType> OnShieldDestroyed;
    // Fired for every broken shield, also if its effect is suppressed.
    public event Action<ShieldType> OnShieldBroken;
    public event Action OnShieldsRefilled;
    public event Action<PlannedBossAttack> OnBossAttackPlanned;
    public event Action<Player, int> OnPlayerAttackDamageChanged;
    // Fired for every hit taken, with the damage dealt (drives modular hit-threshold triggers).
    public event Action<int> OnHitTaken;

    public BossController(IRandom random)
    {
        _random = random;
        _shields.OnChanged += (type, value) => OnShieldChanged?.Invoke(type, value);
    }

    public void Initialize(BossData data, Difficulty difficulty = Difficulty.Advanced)
    {
        _data = data;
        BossName = data.bossName;
        MaxHP = data.GetMaxHP(difficulty);
        CurrentHP = MaxHP;
        _shields.Refill(default);
        AttackBonusDamage = 0;
        PoisonTokens = 0;
        _damagePerPoisonToken = 1;
        _nextAttackReduction = 0;
        PlannedAttacks.Clear();

        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }

    public void SetPlayers(IReadOnlyList<Player> players)
    {
        _players = players ?? new List<Player>();
    }

    // Refills shields to the boss's configured starting values (called each Shield Phase).
    public void ResetShields()
    {
        if (_data == null)
            return;

        _disarmedShieldTriggers.Clear();
        _poisonOnShieldBreak.Clear();
        _shields.Refill(_data.initialShields);
        OnShieldsRefilled?.Invoke();
    }

    // Plans one attack per player, each with its own rolled damage (called each Planning Phase).
    public void PlanAttacks()
    {
        PlannedAttacks.Clear();

        if (_data == null || _data.attacks == null || _data.attacks.Count == 0 || _players.Count == 0)
            return;

        BossAttack chosen = _data.attacks[_random.Range(0, _data.attacks.Count)];
        foreach (Player target in ResolveTargets(chosen))
        {
            int damage = _random.Range(chosen.minDamage, chosen.maxDamage + 1) + AttackBonusDamage;
            var planned = new PlannedBossAttack(chosen, target, damage);
            planned.ReduceDamage(_nextAttackReduction);
            PlannedAttacks.Add(planned);
            OnBossAttackPlanned?.Invoke(planned);
            OnPlayerAttackDamageChanged?.Invoke(target, planned.Damage);
        }
        _nextAttackReduction = 0;
    }

    private List<Player> ResolveTargets(BossAttack attack)
    {
        var targets = new List<Player>();
        switch (attack.target)
        {
            case BossAttackTarget.SingleRandomPlayer:
                targets.Add(_players[_random.Range(0, _players.Count)]);
                break;
            case BossAttackTarget.AllPlayers:
            case BossAttackTarget.EachPlayer:
            default:
                targets.AddRange(_players);
                break;
        }
        return targets;
    }

    // Lowers every attack of the next plan.
    public void ReduceNextAttacks(int amount) => _nextAttackReduction += Mathf.Max(0, amount);

    // Protection effects reduce the boss attack against the given hero (floored at 0). True if
    // this blocked the attack completely.
    public bool ReducePlayerAttackDamage(Player target, int amount)
    {
        PlannedBossAttack attack = GetPlannedAttack(target);
        if (attack == null || amount <= 0)
            return false;

        bool wasThreat = attack.Damage > 0;
        attack.ReduceDamage(amount);
        OnPlayerAttackDamageChanged?.Invoke(target, attack.Damage);
        return wasThreat && attack.Damage == 0;
    }

    // The attack against one hero hits another one instead, whose own attack is dropped.
    public void RedirectAttack(Player from, Player to)
    {
        PlannedBossAttack attack = GetPlannedAttack(from);
        if (attack == null || from == to)
            return;

        PlannedAttacks.Remove(GetPlannedAttack(to));
        attack.Redirect(to);
        OnPlayerAttackDamageChanged?.Invoke(from, 0);
        OnPlayerAttackDamageChanged?.Invoke(to, attack.Damage);
    }

    public PlannedBossAttack GetPlannedAttack(Player player)
    {
        foreach (PlannedBossAttack attack in PlannedAttacks)
        {
            if (attack.Target == player)
                return attack;
        }
        return null;
    }

    // Cleanse removes the status effect of the boss attack against the given hero.
    public void RemovePlayerAttackStatusEffect(Player target)
    {
        PlannedBossAttack attack = GetPlannedAttack(target);
        if (attack == null)
            return;

        attack.RemoveStatusEffect();
        OnPlayerAttackDamageChanged?.Invoke(target, attack.Damage);
    }

    public void AddPoisonTokens(int amount)
    {
        if (amount <= 0)
            return;

        PoisonTokens += amount;
        OnPoisonTokensChanged?.Invoke(PoisonTokens);
    }

    public void AddAttackBonus(int amount)
    {
        if (amount <= 0)
            return;

        AttackBonusDamage += amount;
        foreach (PlannedBossAttack attack in PlannedAttacks)
        {
            attack.IncreaseDamage(amount);
            OnPlayerAttackDamageChanged?.Invoke(attack.Target, attack.Damage);
        }
    }

    public void AddAttackBonusForPlayer(Player target, int amount)
    {
        if (target == null || amount <= 0)
            return;

        PlannedBossAttack attack = GetPlannedAttack(target);
        if (attack != null)
        {
            attack.IncreaseDamage(amount);
            OnPlayerAttackDamageChanged?.Invoke(target, attack.Damage);
        }
    }

    public int GetShield(ShieldType type) => _shields[type];

    public void IncreaseShield(ShieldType type, int amount) => _shields.Increase(type, amount);

    // Restores HP directly, capped at max HP.
    public void Heal(int amount)
    {
        if (amount <= 0)
            return;

        CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }

    public Player GetRandomPlayer()
    {
        if (_players == null || _players.Count == 0)
            return null;

        return _players[_random.Range(0, _players.Count)];
    }

    // From now on every poison token deals more damage.
    public void AddPoisonDamage(int amountPerToken) => _damagePerPoisonToken += Mathf.Max(0, amountPerToken);

    public void ClearPoison()
    {
        PoisonTokens = 0;
        OnPoisonTokensChanged?.Invoke(PoisonTokens);
    }

    // Called each Status phase: every poison token deals its damage to the boss's HP.
    public void TickPoison()
    {
        LoseHP(PoisonDamage);
    }

    // Damages only the given shield (no HP overflow). Fires its destroy trigger unless disarmed.
    public void DamageShield(ShieldType type, int amount)
    {
        if (amount > 0)
            HitShield(type, amount);
    }

    // Returns the damage that exceeds the shield.
    private int HitShield(ShieldType type, int amount, bool ignoreShieldEffect = false)
    {
        int overflow = _shields.Absorb(type, amount, out bool destroyed);
        if (destroyed)
            HandleShieldDestroyed(type, ignoreShieldEffect);
        return overflow;
    }

    // Arms the shield: breaking it adds the given poison tokens once (consumed on break).
    public void ArmShieldBreakPoison(ShieldType type, int amount)
    {
        if (amount > 0)
            _poisonOnShieldBreak[type] = amount;
    }

    // The next destruction of this shield fires no shield trigger (consumed on use).
    public void DisarmShieldTrigger(ShieldType type)
    {
        _disarmedShieldTriggers.Add(type);
    }

    private void HandleShieldDestroyed(ShieldType type, bool ignoreShieldEffect)
    {
        OnShieldBroken?.Invoke(type);

        // Disarmed shields (Shield Strike suppress) do not raise the destroy event.
        if (_disarmedShieldTriggers.Remove(type))
            return;

        if (!ignoreShieldEffect)
            OnShieldDestroyed?.Invoke(type);

        if (_poisonOnShieldBreak.TryGetValue(type, out int poison))
        {
            _poisonOnShieldBreak.Remove(type);
            AddPoisonTokens(poison);
        }
    }

    // Applies damage of the given type: shield absorbs first, any overflow hits HP. Returns the
    // lost HP. With ignoreShieldEffect, a broken shield fires no shield trigger.
    public int TakeDamage(int amount, DamageType type, bool ignoreShieldEffect = false)
    {
        if (amount <= 0)
            return 0;

        int hpBefore = CurrentHP;

        // Poison does not touch shields or HP now; it adds tokens that tick each Status phase.
        if (type == DamageType.Poison)
        {
            AddPoisonTokens(amount);
        }
        else
        {
            // True damage has no matching shield and hits HP directly.
            int hpDamage = type.TryGetShield(out ShieldType shield) ? HitShield(shield, amount, ignoreShieldEffect) : amount;
            LoseHP(hpDamage);
        }

        int lost = hpBefore - CurrentHP;
        OnHitTaken?.Invoke(amount);
        return lost;
    }

    // Loses health without being hit, e.g. through poison.
    public void LoseHP(int amount)
    {
        if (amount <= 0)
            return;

        CurrentHP = Mathf.Max(0, CurrentHP - amount);
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
    }
}
