using System;
using System.Collections.Generic;

// Executes the effects of a played card, one at a time. Every effect pauses its card until
// acknowledged (popup close, target pick, or a finished extra turn). Extra turns nest
// cleanly because each played card owns its own CardResolution.
public class CardEffectResolver
{
    private readonly BossController _boss;
    private readonly Action<string> _log;
    private readonly ICardInteraction _interaction;
    private readonly IRandom _random;
    private readonly HashSet<DamageType> _attackTypesPlayedThisRound = new HashSet<DamageType>();

    public event Action<DamageType, int> OnAttackEffectExecuted;

    public bool WasAttackTypePlayedThisRound(DamageType type) => _attackTypesPlayedThisRound.Contains(type);

    public CardEffectResolver(BossController boss, Action<string> log, ICardInteraction interaction, IRandom random)
    {
        _boss = boss;
        _log = log;
        _interaction = interaction;
        _random = random;
    }

    // Supports only work if a matching Attack was played earlier in the same round.
    public void ResetRound()
    {
        _attackTypesPlayedThisRound.Clear();
    }

    public void Resolve(Player player, CardData card)
    {
        player.RecordPlayedCard(card);
        var resolution = new CardResolution(player, card);

        if (resolution.EffectCount == 0)
        {
            Report(resolution, $"'{card.cardName}' has no effects configured.");
            return;
        }

        ProcessQueue(resolution);
    }

    // Call when the card's pending input (popup close, target pick, extra turn) is handled.
    public void CompleteInteraction(CardResolution card)
    {
        if (card == null || !card.IsWaitingForInteraction)
            return;

        card.ResumeFromInteraction();
        ProcessQueue(card);
    }

    private void ProcessQueue(CardResolution card)
    {
        while (card.RemainingEffectCount > 0 && !card.IsWaitingForInteraction)
            Dispatch(card, card.DequeueEffect());

        if (!card.IsWaitingForInteraction && !card.IsFinished)
        {
            card.Finish();
            _interaction.OnCardFullyResolved(card);
        }
    }

    private void Dispatch(CardResolution card, CardEffect effect)
    {
        _log($"Player {card.Player.PlayerNumber} resolving effect {card.EffectCount - card.RemainingEffectCount}/{card.EffectCount}: {effect?.GetType().Name}");

        switch (effect)
        {
            case AttackCardEffect attack:
                ResolveAttackEffect(card, attack);
                break;
            case AttackBoostCardEffect attackBoost:
                ResolveAttackBoostEffect(card, attackBoost);
                break;
            case ShieldStrikeCardEffect shieldStrike:
                ResolveShieldStrikeEffect(card, shieldStrike);
                break;
            case SupportCardEffect support:
                ResolveSupportEffect(card, support);
                break;
            case ProtectionCardEffect protection:
                ResolveProtectionEffect(card, protection);
                break;
            case LightningCardEffect lightning:
                ResolveLightningEffect(card, lightning);
                break;
            case HealCardEffect heal:
                ResolveHealEffect(card, heal);
                break;
            case DrawCardEffect draw:
                ResolveDrawEffect(card, draw);
                break;
            case RemoveStatusCardEffect removeStatus:
                ResolveRemoveStatusEffect(card, removeStatus);
                break;
            case ExtraTurnCardEffect extraTurn:
                ResolveExtraTurnEffect(card, extraTurn);
                break;
            case CleanseAttackCardEffect cleanse:
                ResolveCleanseAttackEffect(card, cleanse);
                break;
            case SpecialCardEffect special:
                ResolveSpecialEffect(card, special);
                break;
            case null:
                Report(card, $"'{card.Card.cardName}' contains an empty effect entry.");
                break;
        }
    }

    public int Evaluate(EffectValue value, Player player) =>
        value.Evaluate(_interaction.CurrentRound, _interaction.BossAttackAgainst(player), _random);

    private void ResolveAttackEffect(CardResolution card, AttackCardEffect effect)
    {
        Player player = card.Player;
        int amount = Evaluate(effect.damage, player);
        int boost = player.ConsumePendingAttackBoost();
        amount += boost;
        string message = boost > 0
            ? $"Player {player.PlayerNumber} used a boosted {effect.damageType} attack for {amount} damage (+{boost} boost)."
            : $"Player {player.PlayerNumber} used a {effect.damageType} attack for {amount} damage.";
        Report(card, message, () =>
        {
            _boss.TakeDamage(amount, effect.damageType);
            _attackTypesPlayedThisRound.Add(effect.damageType);
            OnAttackEffectExecuted?.Invoke(effect.damageType, amount);
        });
    }

    private void ResolveAttackBoostEffect(CardResolution card, AttackBoostCardEffect effect)
    {
        Player player = card.Player;
        int amount = Evaluate(effect.boost, player);
        Report(card, $"Player {player.PlayerNumber}'s next attack is boosted by {amount}.", () =>
        {
            player.AddPendingAttackBoost(amount);
        });
    }

    private void ResolveShieldStrikeEffect(CardResolution card, ShieldStrikeCardEffect effect)
    {
        Player player = card.Player;
        int amount = Evaluate(effect.damage, player);
        string message = $"After closing this, click a boss shield to reduce it by {amount}.";
        _log(message);
        card.PauseForInteraction();
        _interaction.RequestShieldTarget(card, effect, amount, message);
    }

    private void ResolveSupportEffect(CardResolution card, SupportCardEffect effect)
    {
        Player player = card.Player;
        if (!_attackTypesPlayedThisRound.Contains(effect.damageType))
        {
            Report(card, $"A {effect.damageType} attack must be played earlier this round.");
            return;
        }

        int amount = Evaluate(effect.damage, player);
        Report(card, $"Player {player.PlayerNumber} used a {effect.damageType} support for {amount} damage.", () =>
        {
            _boss.TakeDamage(amount, effect.damageType);
        });
    }

    private void ResolveProtectionEffect(CardResolution card, ProtectionCardEffect effect)
    {
        Player player = card.Player;
        int amount = Evaluate(effect.protection, player);

        if (TryReusePreviousTarget(card, effect.targetMode, out Player previous))
        {
            Report(card, $"Protection: Player {previous.PlayerNumber}'s boss attack is reduced by {amount}.", () =>
            {
                _boss.ReducePlayerAttackDamage(previous, amount);
            });
            return;
        }

        string message = $"Protection: after closing this, choose a player to reduce their boss attack by {amount}.";
        _log(message);
        card.PauseForInteraction();
        _interaction.RequestProtectionTarget(card, amount, message);
    }

    private void ResolveLightningEffect(CardResolution card, LightningCardEffect effect)
    {
        Player player = card.Player;
        Report(card, $"Player {player.PlayerNumber} gains {effect.additionalActions} additional action(s).", () =>
        {
            _interaction.GrantExtraActions(player, effect.additionalActions);
        });
    }

    private void ResolveHealEffect(CardResolution card, HealCardEffect effect)
    {
        Player player = card.Player;
        // Hero health is intentionally tracked on physical counters, not in the app.
        int amount = Evaluate(effect.healing, player);
        Report(card, $"{DescribeTargets(player, effect.targetMode)} recover {amount} health on their counter(s).");
    }

    private void ResolveDrawEffect(CardResolution card, DrawCardEffect effect)
    {
        Player player = card.Player;
        // Physical draw piles are handled by the players; the app only reports the instruction.
        int amount = Evaluate(effect.cardsToDraw, player);
        Report(card, $"{DescribeTargets(player, effect.targetMode)} draw {amount} card(s).");
    }

    private void ResolveRemoveStatusEffect(CardResolution card, RemoveStatusCardEffect effect)
    {
        Player player = card.Player;
        int amount = Evaluate(effect.tokensToRemove, player);
        Report(card, $"{DescribeTargets(player, effect.targetMode)} may remove {amount} status token(s).");
    }

    private void ResolveExtraTurnEffect(CardResolution card, ExtraTurnCardEffect effect)
    {
        Player player = card.Player;
        // ActivePlayer mode behaves exactly like Lightning: the acting player keeps the turn.
        if (effect.targetMode == TargetMode.ActivePlayer)
        {
            Report(card, $"Player {player.PlayerNumber} takes an additional action immediately.", () =>
            {
                _interaction.GrantExtraActions(player, 1);
            });
            return;
        }

        if (TryReusePreviousTarget(card, effect.targetMode, out Player previous))
        {
            string message = $"Player {previous.PlayerNumber} takes an immediate turn.";
            _log(message);
            card.PauseForInteraction();
            _interaction.RequestExtraTurnTarget(card, previous, message);
            return;
        }

        string prompt = "Choose a player to take an immediate turn (they may choose themselves).";
        _log(prompt);
        card.PauseForInteraction();
        _interaction.RequestExtraTurnTarget(card, null, prompt);
    }

    private void ResolveCleanseAttackEffect(CardResolution card, CleanseAttackCardEffect effect)
    {
        if (TryReusePreviousTarget(card, effect.targetMode, out Player previous))
        {
            Report(card, $"Player {previous.PlayerNumber}'s boss attack loses its status effect.", () =>
            {
                _boss.RemovePlayerAttackStatusEffect(previous);
            });
            return;
        }

        string message = "Choose a player whose boss attack loses its status effect (damage is unchanged).";
        _log(message);
        card.PauseForInteraction();
        _interaction.RequestCleanseTarget(card, message);
    }

    // PreviousTarget reuses the target from the prior effect on this card; falls back to
    // OnePlayer (prompt) when no target was chosen yet.
    private bool TryReusePreviousTarget(CardResolution card, TargetMode mode, out Player target)
    {
        target = mode == TargetMode.PreviousTarget ? card.LastSelectedTarget : null;
        return target != null;
    }

    private void ResolveSpecialEffect(CardResolution card, SpecialCardEffect effect)
    {
        Report(card, string.IsNullOrWhiteSpace(effect.description) ? "Special effect resolved." : effect.description);
    }

    private string DescribeTargets(Player player, TargetMode mode)
    {
        switch (mode)
        {
            case TargetMode.AllPlayers: return "All players";
            case TargetMode.TwoPlayers: return "Two chosen players";
            case TargetMode.OnePlayer: return "One chosen player";
            default: return $"Player {player.PlayerNumber}";
        }
    }

    // Reports an effect and pauses the card until the popup is acknowledged.
    private void Report(CardResolution card, string message, Action onAcknowledge = null)
    {
        _log(message);
        card.PauseForInteraction();
        _interaction.ShowMessage(card, "Card Effect", message, onAcknowledge);
    }
}
