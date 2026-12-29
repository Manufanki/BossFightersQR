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

    // Warrior Dwarf from the rulebook. The players set the real value in the settings.
    public const int DefaultMaxHealth = 24;

    public static readonly IReadOnlyList<StatusEffectType> TokenTypes =
        Enum.GetValues(typeof(StatusEffectType)).Cast<StatusEffectType>().Where(type => type != StatusEffectType.None).ToArray();

    private List<CardData> _playedCards = new List<CardData>();
    private Dictionary<StatusEffectType, int> _tokens;
    private int _maxHealth;

    public int PlayerNumber => playerNumber;
    public string DisplayName => string.IsNullOrWhiteSpace(name) ? DefaultName : name;

    // Seat at the table (see Party), or null if the fight was started without the menu.
    public int? Seat { get; }
    public HeroType HeroType => heroType;
    public ClassType ClassType => classType;

    public int ActionsRemaining { get; private set; }
    public bool HasActionsRemaining => ActionsRemaining > 0;

    public IReadOnlyList<CardData> PlayedCards => PlayedCardsList;

    // Bonus damage added to this player's next attack effect, then consumed.
    public int PendingAttackBoost { get; private set; }

    // Unity-deserialized instances skip the constructor, so initialize this on first use.
    private List<CardData> PlayedCardsList => _playedCards ??= new List<CardData>();

    public event Action<Player> OnActionsChanged;

    public int MaxHealth => _maxHealth > 0 ? _maxHealth : DefaultMaxHealth;
    public int Health { get; private set; }

    // Raised when health, starting health or tokens change.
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
        : $"Spieler {playerNumber}";

    // Full health and no tokens, as at the start of a fight.
    public void ResetVitals()
    {
        _tokens = new Dictionary<StatusEffectType, int>();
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
        if (type == StatusEffectType.None)
            return;

        _tokens ??= new Dictionary<StatusEffectType, int>();
        _tokens[type] = Mathf.Max(0, count);
        OnVitalsChanged?.Invoke(this);
    }

    // Resets the action budget and clears all per-round turn state (called each Action phase).
    public void StartRound(int actionsPerRound)
    {
        ActionsRemaining = actionsPerRound;
        PlayedCardsList.Clear();
        PendingAttackBoost = 0;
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
