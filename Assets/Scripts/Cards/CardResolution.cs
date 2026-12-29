using System;
using System.Collections.Generic;

// One played card while it resolves its effects from top to bottom. State is kept per card
// (not per player) so a card can be suspended while an extra turn plays another card, even
// when the same player takes that turn.
public sealed class CardResolution : IEffectContext
{
    private const string PopupTitle = "Card Effect";

    private readonly CardData _card;
    private readonly CardEffectResolver _resolver;
    private readonly ICardInteraction _interaction;
    private readonly IRandom _random;
    private readonly Action _onFinished;
    private int _nextEffect;

    // Open interactions of the current effect, plus one while its Resolve method runs.
    private int _pending;

    public Player Player { get; }
    public BossController Boss { get; }
    public HeroTracker Heroes { get; }
    public Player PreviousTarget { get; private set; }

    public CardResolution(Player player, CardData card, CardEffectResolver resolver, BossController boss,
        HeroTracker heroes, ICardInteraction interaction, IRandom random, Action onFinished)
    {
        Player = player;
        Boss = boss;
        Heroes = heroes;
        _card = card;
        _resolver = resolver;
        _interaction = interaction;
        _random = random;
        _onFinished = onFinished;
    }

    public void Start()
    {
        if (_card.effects == null || _card.effects.Count == 0)
        {
            _pending++;
            Report($"'{_card.cardName}' has no effects configured.");
            Complete();
            return;
        }

        ResolveNextEffect();
    }

    private void ResolveNextEffect()
    {
        int count = _card.effects?.Count ?? 0;
        if (_nextEffect >= count)
        {
            _onFinished();
            return;
        }

        CardEffect effect = _card.effects[_nextEffect++];
        Log($"Player {Player.PlayerNumber} resolving effect {_nextEffect}/{count}: {effect?.GetType().Name}");

        _pending++;
        if (effect != null)
            effect.Resolve(this);
        else
            Report($"'{_card.cardName}' contains an empty effect entry.");
        Complete();
    }

    private void Complete()
    {
        if (--_pending == 0)
            ResolveNextEffect();
    }

    public int Evaluate(EffectValue value)
    {
        int bossAttack = Boss.GetPlannedAttack(Player)?.Damage ?? 0;
        return value.Evaluate(_interaction.CurrentRound, bossAttack, _random);
    }

    public bool WasAttackPlayedThisRound(DamageType type) => _resolver.WasAttackTypePlayedThisRound(type);
    public void RegisterAttack(DamageType type, int amount) => _resolver.RegisterAttack(type, amount);
    public void GrantExtraActions(int count) => _interaction.GrantExtraActions(Player, count);
    public void Log(string message) => _resolver.Log(message);

    public void Report(string message, Action onAcknowledged = null)
    {
        Log(message);
        _pending++;
        _interaction.ShowMessage(PopupTitle, message, () =>
        {
            onAcknowledged?.Invoke();
            Complete();
        });
    }

    public void ChoosePlayer(string prompt, Action<Player> onChosen, Func<Player, bool> canChoose = null)
    {
        Log(prompt);
        _pending++;
        _interaction.ShowMessage(PopupTitle, prompt);
        _interaction.SelectPlayer(target =>
        {
            PreviousTarget = target;
            onChosen(target);
            Complete();
        }, canChoose);
    }

    public void ChooseShield(string prompt, Action<ShieldType> onChosen)
    {
        Log(prompt);
        _pending++;
        _interaction.ShowMessage(PopupTitle, prompt);
        _interaction.SelectShield(type =>
        {
            onChosen(type);
            Complete();
        });
    }

    public void GrantExtraTurn(Player target)
    {
        _pending++;
        _interaction.BeginExtraTurn(target, Complete);
    }
}
