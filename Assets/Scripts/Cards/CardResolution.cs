using System;
using System.Collections.Generic;
using System.Linq;

// One played card while it resolves its effects from top to bottom. State is kept per card
// (not per player) so a card can be suspended while an extra turn plays another card, even
// when the same player takes that turn.
public sealed class CardResolution : IEffectContext
{
    private string PopupTitle => _card.Title;

    private readonly CardData _card;
    private readonly CardEffectResolver _resolver;
    private readonly ICardInteraction _interaction;
    private readonly IRandom _random;
    private readonly Action _onFinished;
    private readonly CardPlay _play;
    private readonly IReadOnlyList<NextCardModifier> _modifiers;

    // What earlier cards add once the effects of this card are done.
    private readonly Queue<Action> _followUps = new Queue<Action>();
    private int _nextEffect;

    private readonly List<string> _unusedSources = new List<string>();

    // Open interactions of the current effect, plus one while its Resolve method runs.
    private int _pending;

    public Player Player { get; }
    public BossController Boss { get; }
    public HeroTracker Heroes { get; }
    public Player PreviousTarget { get; private set; }
    public int AttackDamage { get; private set; }

    public CardResolution(Player player, CardData card, CardPlay play, IReadOnlyList<NextCardModifier> modifiers, CardEffectResolver resolver, BossController boss,
        HeroTracker heroes, ICardInteraction interaction, IRandom random, Action onFinished)
    {
        Player = player;
        Boss = boss;
        Heroes = heroes;
        _card = card;
        _play = play;
        _modifiers = modifiers.Where(modifier => modifier.Fits(card)).ToList();
        foreach (NextCardModifier modifier in _modifiers)
            AddFollowUps(modifier.Effect);
        foreach (NextCardModifier modifier in modifiers.Except(_modifiers))
            _unusedSources.Add(modifier.Source);
        _resolver = resolver;
        _interaction = interaction;
        _random = random;
        _onFinished = onFinished;
    }

    public void Start()
    {
        _pending++;
        foreach (string source in _unusedSources)
            Report(Texts.Format($"{source} hat keine Wirkung, weil {_card.Title} nicht dazu passt."));
        if (_card.effects == null || _card.effects.Count == 0)
            Report(Texts.Format($"Diese Karte hat noch keinen Effekt."));
        Complete();
    }

    private void AddFollowUps(NextCardCardEffect modifier)
    {
        if (modifier.healsByAttack)
            _followUps.Enqueue(() => new HealCardEffect { healing = new EffectValue { constant = AttackDamage } }.Resolve(this));
        if (modifier.lightning > 0)
            _followUps.Enqueue(() => GrantLightning(modifier.lightning));
        if (modifier.repeats)
            _followUps.Enqueue(() => Announce(Texts.Format($"{_card.Title} wird wiederholt."), () =>
            {
                _pending++;
                _resolver.Repeat(Player, _card, Complete);
            }));
    }

    private void ResolveNextEffect()
    {
        int count = _card.effects?.Count ?? 0;
        if (_nextEffect >= count)
        {
            if (_followUps.Count == 0)
            {
                _onFinished();
                return;
            }

            _pending++;
            _followUps.Dequeue()();
            Complete();
            return;
        }

        CardEffect effect = _card.effects[_nextEffect++];
        Log($"{Player.DisplayName} resolving effect {_nextEffect}/{count}: {effect?.GetType().Name}");

        _pending++;
        if (effect != null)
            effect.Resolve(this);
        else
            Report(Texts.Format($"Diese Karte enthält einen leeren Effekt."));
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

    public void RegisterAttack(DamageType type, int amount)
    {
        if (type.IsAttack())
            AttackDamage += amount;
        Player.RecordAttack(type);
        _resolver.RegisterAttack(type, amount);
    }

    public int TakeBonus(CardKind kind, DamageType type) => _modifiers.Sum(modifier => modifier.TakeBonus(kind, type));
    public void SkipRemainingEffects() => _nextEffect = _card.effects.Count;
    public void ModifyNextCard(NextCardCardEffect modifier) => _resolver.ModifyNextCard(_card.Title, modifier);
    public bool TryClaimFirstWound() => _interaction.TryClaimFirstWound();
    public void PreventNextRecurringAbility() => _interaction.PreventNextRecurringAbility();
    public void GrantExtraActions(int count) => _interaction.GrantExtraActions(Player, count);

    public void GrantLightning(int count)
    {
        if (_play.IgnoresLightning)
            Report(Texts.Get("Der Blitz auf dieser Karte wird ignoriert."));
        else
            Announce(Texts.Format($"{Player.DisplayName}: {GameText.GetActions(count)} mehr."), () => GrantExtraActions(count));
    }

    public bool RepeatLastAttackCard()
    {
        _pending++;
        if (_resolver.RepeatLastAttackCard(Player, Complete))
            return true;

        _pending--;
        return false;
    }

    public void Log(string message) => _resolver.Log(message);

    public void Report(string message, Action onAcknowledged = null) => Show(message, onAcknowledged, CardMessage.Report);
    public void Announce(string message, Action onAcknowledged = null) => Show(message, onAcknowledged, CardMessage.Announcement);

    private void Show(string message, Action onAcknowledged, CardMessage kind)
    {
        Log(message);
        _pending++;
        _interaction.ShowMessage(PopupTitle, message, kind, () =>
        {
            onAcknowledged?.Invoke();
            Complete();
        });
    }

    public void Choose(string question, Question about, params ChoiceOption[] options)
    {
        Log(question);
        _pending++;
        _interaction.ShowChoice(PopupTitle, question, options.Select(option => new ChoiceOption(option.Text, () =>
        {
            option.OnChosen?.Invoke();
            Complete();
        })).ToArray(), about);
    }

    public void ChoosePlayer(string prompt, Question about, Action<Player> onChosen, Func<Player, bool> canChoose = null)
    {
        Log(prompt);
        _pending++;
        _interaction.ShowMessage(PopupTitle, prompt, CardMessage.Prompt);
        about.Card = _card;
        _interaction.SelectPlayer(prompt, about, target =>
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
        _interaction.ShowMessage(PopupTitle, prompt, CardMessage.Prompt);
        _interaction.SelectShield(prompt, type =>
        {
            onChosen(type);
            Complete();
        });
    }

    public void GrantExtraTurn(Player target, CardPlay play)
    {
        _pending++;
        _interaction.BeginExtraTurn(target, Complete, play);
    }
}
