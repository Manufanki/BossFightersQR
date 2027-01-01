using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A hero seat at the table: identity, the per-round action budget, and the cards played
// this round. The state of a card being resolved lives in CardResolution. Hands and piles stay
// physical; health and status tokens are only used while the app tracks them (HeroTracker).
[Serializable]
public class Player
{
    [SerializeField] private int playerNumber;
    [SerializeField] private string name;
    [SerializeField] private HeroType heroType;
    [SerializeField] private ClassType classType;

    // Warrior Dwarf from the rulebook. Used while the cards of the hero are not known.
    public const int DefaultMaxHealth = 24;

    // Slime and curses are cards, so they have no tokens.
    public static readonly IReadOnlyList<StatusEffectType> TokenTypes = new[]
    {
        StatusEffectType.Poison, StatusEffectType.Panic, StatusEffectType.Paralysis, StatusEffectType.Fire
    };

    private List<CardData> _playedCards = new List<CardData>();
    private Dictionary<StatusEffectType, int> _tokens;
    private int _maxHealth;
    private List<CurseCardData> _curses = new List<CurseCardData>();
    private List<Ward> _wards = new List<Ward>();
    private HashSet<DamageType> _attacksThisRound = new HashSet<DamageType>();

    public int PlayerNumber => playerNumber;
    public string DisplayName => string.IsNullOrWhiteSpace(name) ? DefaultName : name;

    // Seat at the table (see Party), or null if the fight was started without the menu.
    public int? Seat { get; }
    public HeroType HeroType => heroType;
    public ClassType ClassType => classType;

    // Upgraded hero and class cards bring an ability, see HeroAbilities.
    public bool IsHeroUpgraded { get; set; }
    public bool IsClassUpgraded { get; set; }

    // The hand limit printed on both cards, or 0 if the cards are not known.
    public int BaseHandLimit { get; private set; }
    public bool HasKnownCards => BaseHandLimit > 0;
    public int HandLimit => Mathf.Max(0, BaseHandLimit - HandLimitReduction);

    // Health and hand limit are the sum of both cards.
    public void UseCards(HeroCardData hero, HeroCardData heroClass)
    {
        IsHeroUpgraded = hero.IsUpgrade;
        IsClassUpgraded = heroClass.IsUpgrade;
        BaseHandLimit = hero.handCards + heroClass.handCards;
        SetMaxHealth(hero.health + heroClass.health);
    }

    public bool Has(HeroType ability) => IsHeroUpgraded && heroType == ability;
    public bool Has(ClassType ability) => IsClassUpgraded && classType == ability;

    public int ActionsRemaining { get; private set; }
    public bool HasActionsRemaining => ActionsRemaining > 0;

    public IReadOnlyList<CardData> PlayedCards => PlayedCardsList;

    // Bonus damage added to this player's next attack effect, then consumed.
    public int PendingAttackBoost { get; private set; }

    // Attacks and supports of this round are weaker by this much.
    public int AttackPenalty { get; private set; }
    public void AddAttackPenalty(int amount) => AttackPenalty += Mathf.Max(0, amount);
    public int WeakenAttack(int amount, bool isAttack = true) => isAttack ? Mathf.Max(0, amount - AttackPenalty) : amount;

    // Unity-deserialized instances skip the constructor, so initialize this on first use.
    private List<CardData> PlayedCardsList => _playedCards ??= new List<CardData>();

    public event Action<Player> OnActionsChanged;

    public int MaxHealth => _maxHealth > 0 ? _maxHealth : DefaultMaxHealth;
    public int Health { get; private set; }

    // Curses lie face down until the next Action phase; only then they become active.
    public int HiddenCurses { get; private set; }
    public IReadOnlyList<CurseCardData> Curses => CursesList;
    private List<CurseCardData> CursesList => _curses ??= new List<CurseCardData>();

    private List<Ward> Wards => _wards ??= new List<Ward>();
    private HashSet<DamageType> AttacksThisRound => _attacksThisRound ??= new HashSet<DamageType>();

    // Attacks and protections this hero played in the running round.
    public bool HasAttackedThisRound => AttacksThisRound.Count > 0;
    public bool HasAttackedThisRoundWith(DamageType type) => AttacksThisRound.Contains(type);
    public bool HasProtectedThisRound { get; private set; }

    // How many cards less than usual the hero may hold.
    public int HandLimitReduction => GetTokens(StatusEffectType.Paralysis)
        + Curses.Where(curse => curse.rule == CurseRule.LowersHandLimit).Sum(curse => curse.amount);

    // Raised when health, starting health, tokens or curses change.
    public event Action<Player> OnVitalsChanged;

    public Player(int playerNumber, string name = null, HeroType heroType = HeroType.All, ClassType classType = ClassType.All,
        int? seat = null)
    {
        this.playerNumber = playerNumber;
        this.name = name;
        this.heroType = heroType;
        this.classType = classType;
        Seat = seat;
    }

    private string DefaultName => heroType != HeroType.All && classType != ClassType.All
        ? GameText.GetName(heroType, classType)
        : Texts.Format($"Spieler {playerNumber}");

    // Full health and no tokens, as at the start of a fight.
    public void ResetVitals()
    {
        _tokens = new Dictionary<StatusEffectType, int>();
        CursesList.Clear();
        HiddenCurses = 0;
        Wards.Clear();
        Health = MaxHealth;
        OnVitalsChanged?.Invoke(this);
    }

    // Health never exceeds the starting health.
    public void SetHealth(int health)
    {
        Health = Mathf.Clamp(health, 0, MaxHealth);
        OnVitalsChanged?.Invoke(this);
    }

    // Changing the starting health during a fight keeps the damage taken so far.
    public void SetMaxHealth(int maxHealth)
    {
        int damageTaken = MaxHealth - Health;
        _maxHealth = Mathf.Max(1, maxHealth);
        SetHealth(Mathf.Max(1, MaxHealth - damageTaken));
    }

    public int GetTokens(StatusEffectType type) =>
        _tokens != null && _tokens.TryGetValue(type, out int count) ? count : 0;

    public void SetTokens(StatusEffectType type, int count)
    {
        if (!TokenTypes.Contains(type))
            return;

        _tokens ??= new Dictionary<StatusEffectType, int>();
        _tokens[type] = Mathf.Max(0, count);
        OnVitalsChanged?.Invoke(this);
    }

    public void AddHiddenCurses(int count)
    {
        HiddenCurses += count;
        OnVitalsChanged?.Invoke(this);
    }

    public void ClearHiddenCurses() => AddHiddenCurses(-HiddenCurses);

    public void AddCurse(CurseCardData curse)
    {
        CursesList.Add(curse);
        OnVitalsChanged?.Invoke(this);
    }

    public void RemoveCurse(CurseCardData curse)
    {
        if (CursesList.Remove(curse))
            OnVitalsChanged?.Invoke(this);
    }

    public bool HasWard(Ward ward) => Wards.Contains(ward);
    public void AddWard(Ward ward) => Wards.Add(ward);
    public void RemoveWard(Ward ward) => Wards.Remove(ward);

    public void RecordAttack(DamageType type)
    {
        if (type.IsAttack())
            AttacksThisRound.Add(type);
    }

    public void RecordProtection() => HasProtectedThisRound = true;

    // Resets the action budget and clears all per-round turn state (called each Action phase).
    public void StartRound(int actionsPerRound)
    {
        ActionsRemaining = actionsPerRound;
        PlayedCardsList.Clear();
        PendingAttackBoost = 0;
        AttackPenalty = 0;
        AttacksThisRound.Clear();
        HasProtectedThisRound = false;
        OnActionsChanged?.Invoke(this);
    }

    public void UseAction()
    {
        if (ActionsRemaining > 0)
        {
            ActionsRemaining--;
            OnActionsChanged?.Invoke(this);
        }
    }

    public void AddActions(int amount)
    {
        if (amount > 0)
        {
            ActionsRemaining += amount;
            OnActionsChanged?.Invoke(this);
        }
    }

    public void RecordPlayedCard(CardData card)
    {
        PlayedCardsList.Add(card);
    }

    public void AddPendingAttackBoost(int amount)
    {
        if (amount > 0)
            PendingAttackBoost += amount;
    }

    // Returns the pending boost once and clears it.
    public int ConsumePendingAttackBoost()
    {
        int boost = PendingAttackBoost;
        PendingAttackBoost = 0;
        return boost;
    }
}
