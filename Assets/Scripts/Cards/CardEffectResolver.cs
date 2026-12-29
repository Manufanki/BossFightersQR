using System;
using System.Collections.Generic;

// Starts the resolution of played cards and remembers which attack types were played this
// round. What an effect does is defined by the effect class itself (CardEffect.Resolve).
public class CardEffectResolver
{
    private readonly BossController _boss;
    private readonly HeroTracker _heroes;
    private readonly Action<string> _log;
    private readonly ICardInteraction _interaction;
    private readonly IRandom _random;
    private readonly HashSet<DamageType> _attackTypesPlayedThisRound = new HashSet<DamageType>();

    public event Action<DamageType, int> OnAttackEffectExecuted;

    public CardEffectResolver(BossController boss, HeroTracker heroes, Action<string> log, ICardInteraction interaction, IRandom random)
    {
        _boss = boss;
        _heroes = heroes;
        _log = log;
        _interaction = interaction;
        _random = random;
    }

    // onFinished runs once every effect of the card is resolved and acknowledged.
    public void Resolve(Player player, CardData card, Action onFinished)
    {
        player.RecordPlayedCard(card);
        new CardResolution(player, card, this, _boss, _heroes, _interaction, _random, onFinished).Start();
    }

    // Supports only work if a matching Attack was played earlier in the same round.
    public void ResetRound() => _attackTypesPlayedThisRound.Clear();

    public bool WasAttackTypePlayedThisRound(DamageType type) => _attackTypesPlayedThisRound.Contains(type);

    public void RegisterAttack(DamageType type, int amount)
    {
        _attackTypesPlayedThisRound.Add(type);
        OnAttackEffectExecuted?.Invoke(type, amount);
    }

    public void Log(string message) => _log(message);
}
