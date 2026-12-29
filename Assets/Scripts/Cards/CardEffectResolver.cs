using System;
using System.Collections.Generic;

// Starts the resolution of played cards and remembers what matters beyond one card: the attack
// types of this round, changes to the next card, and the last card with an attack. What an
// effect does is defined by the effect class itself (CardEffect.Resolve).
public class CardEffectResolver
{
    private readonly BossController _boss;
    private readonly HeroTracker _heroes;
    private readonly Action<string> _log;
    private readonly ICardInteraction _interaction;
    private readonly IRandom _random;
    private readonly HashSet<DamageType> _attackTypesPlayedThisRound = new HashSet<DamageType>();
    private List<NextCardModifier> _nextCardModifiers = new List<NextCardModifier>();
    private CardData _lastAttackCard;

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
    public void Resolve(Player player, CardData card, CardPlay play, Action onFinished)
    {
        player.RecordPlayedCard(card);

        // Items are no cards, so whatever waits for the next card keeps waiting.
        var modifiers = new List<NextCardModifier>();
        if (!card.isItem)
            (modifiers, _nextCardModifiers) = (_nextCardModifiers, modifiers);
        if (card.Contains(CardKind.Attack))
            _lastAttackCard = card;

        Start(player, card, play, modifiers, onFinished);
    }

    // The card happens once more, without anything that changed it.
    public void Repeat(Player player, CardData card, Action onFinished) =>
        Start(player, card, default, new List<NextCardModifier>(), onFinished);

    public bool RepeatLastAttackCard(Player player, Action onFinished)
    {
        if (_lastAttackCard == null)
            return false;

        Repeat(player, _lastAttackCard, onFinished);
        return true;
    }

    private void Start(Player player, CardData card, CardPlay play, IReadOnlyList<NextCardModifier> modifiers, Action onFinished) =>
        new CardResolution(player, card, play, modifiers, this, _boss, _heroes, _interaction, _random, onFinished).Start();

    public void ModifyNextCard(string source, NextCardCardEffect effect) =>
        _nextCardModifiers.Add(new NextCardModifier(source, effect));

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
