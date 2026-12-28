using System;
using System.Collections.Generic;

// Executes the effect queue of the player whose card is being resolved, one effect at a
// time. Every effect pauses that player's queue until acknowledged (popup close or target
// pick). Interruption turns nest cleanly because each player owns their own queue.
public class CardEffectResolver
{
    private readonly BossController _boss;
    private readonly Action<string> _log;
    private readonly ICardInteraction _interaction;
    private readonly HashSet<DamageType> _attackTypesPlayedThisRound = new HashSet<DamageType>();

    public event Action<DamageType, int> OnAttackEffectExecuted;
    public event Action<CardEffectResolutionContext> OnEffectResolved;

    public bool WasAttackTypePlayedThisRound(DamageType type) => _attackTypesPlayedThisRound.Contains(type);

    public CardEffectResolver(BossController boss, Action<string> log, ICardInteraction interaction)
    {
        _boss = boss;
        _log = log;
        _interaction = interaction;
    }

    // Supports only work if a matching Attack was played earlier in the same round.
    public void ResetRound()
    {
        _attackTypesPlayedThisRound.Clear();
    }

    public void Resolve(Player player, CardData card)
    {
        player.BeginCard(card);

        if (!player.HasQueuedEffects)
        {
            Report(player, $"'{card.cardName}' has no effects configured.");
            return;
        }

        ProcessQueue(player);
    }

    // Call when the player's pending input (popup close or target pick) is handled.
    public void CompleteInteraction(Player player)
    {
        if (player == null || !player.IsWaitingForInteraction)
            return;

        player.ResumeFromInteraction();
        ProcessQueue(player);
    }

    public void NotifyEffectResolved(CardEffectResolutionContext context)
    {
        if (context != null)
            OnEffectResolved?.Invoke(context);
    }

    private void ProcessQueue(Player player)
    {
        while (player.HasQueuedEffects && !player.IsWaitingForInteraction)
            Dispatch(player, player.DequeueEffect());

        if (!player.HasQueuedEffects && !player.IsWaitingForInteraction && player.CardInPlay != null)
        {
            player.CompleteCard();
            _interaction.OnCardFullyResolved(player);
        }
    }

    private void Dispatch(Player player, CardEffect effect)
    {
        int total = player.CardInPlay?.effects?.Count ?? 0;
        _log($"Player {player.PlayerNumber} resolving effect {total - player.QueuedEffectCount}/{total}: {effect?.GetType().Name}");

        switch (effect)
        {
            case AttackCardEffect attack:
                ResolveAttackEffect(player, attack);
                break;
            case AttackBoostCardEffect attackBoost:
                ResolveAttackBoostEffect(player, attackBoost);
                break;
            case ShieldStrikeCardEffect shieldStrike:
                ResolveShieldStrikeEffect(player, shieldStrike);
                break;
            case SupportCardEffect support:
                ResolveSupportEffect(player, support);
                break;
            case ProtectionCardEffect protection:
                ResolveProtectionEffect(player, protection);
                break;
            case LightningCardEffect lightning:
                ResolveLightningEffect(player, lightning);
                break;
            case HealCardEffect heal:
                ResolveHealEffect(player, heal);
                break;
            case DrawCardEffect draw:
                ResolveDrawEffect(player, draw);
                break;
            case RemoveStatusCardEffect removeStatus:
                ResolveRemoveStatusEffect(player, removeStatus);
                break;
            case ExtraTurnCardEffect extraTurn:
                ResolveExtraTurnEffect(player, extraTurn);
                break;
            case CleanseAttackCardEffect cleanse:
                ResolveCleanseAttackEffect(player, cleanse);
                break;
            case SpecialCardEffect special:
                ResolveSpecialEffect(player, special);
                break;
            case null:
                Report(player, $"'{player.CardInPlay?.cardName}' contains an empty effect entry.");
                break;
        }
    }

    private int Evaluate(EffectValue value, Player player) =>
        value.Evaluate(_interaction.CurrentRound, _interaction.BossAttackAgainst(player));

    private void ResolveAttackEffect(Player player, AttackCardEffect effect)
    {
        int amount = Evaluate(effect.damage, player);
        int boost = player.ConsumePendingAttackBoost();
        amount += boost;
        string message = boost > 0
            ? $"Player {player.PlayerNumber} used a boosted {effect.damageType} attack for {amount} damage (+{boost} boost)."
            : $"Player {player.PlayerNumber} used a {effect.damageType} attack for {amount} damage.";
        Report(player, message, CreateContext(player, CardEffectTypeIds.Attack, CardEffectCategories.Attack,
            amount, effect.damageType), () =>
        {
            _boss.TakeDamage(amount, effect.damageType);
            _attackTypesPlayedThisRound.Add(effect.damageType);
            OnAttackEffectExecuted?.Invoke(effect.damageType, amount);
        });
    }

    private void ResolveAttackBoostEffect(Player player, AttackBoostCardEffect effect)
    {
        int amount = Evaluate(effect.boost, player);
        Report(player, $"Player {player.PlayerNumber}'s next attack is boosted by {amount}.",
            CreateContext(player, CardEffectTypeIds.AttackBoost, CardEffectCategories.Utility, amount), () =>
        {
            player.AddPendingAttackBoost(amount);
        });
    }

    private void ResolveShieldStrikeEffect(Player player, ShieldStrikeCardEffect effect)
    {
        int amount = Evaluate(effect.damage, player);
        string message = $"After closing this, click a boss shield to reduce it by {amount}.";
        _log(message);
        player.PauseForInteraction();
        _interaction.RequestShieldTarget(effect, message);
    }

    private void ResolveSupportEffect(Player player, SupportCardEffect effect)
    {
        if (!_attackTypesPlayedThisRound.Contains(effect.damageType))
        {
            CardEffectResolutionContext rejected = CreateContext(player, CardEffectTypeIds.Support,
                CardEffectCategories.Support, null, effect.damageType);
            rejected.Outcome = CardEffectResolutionOutcome.Rejected;
            Report(player, $"A {effect.damageType} attack must be played earlier this round.", rejected);
            return;
        }

        int amount = Evaluate(effect.damage, player);
        Report(player, $"Player {player.PlayerNumber} used a {effect.damageType} support for {amount} damage.",
            CreateContext(player, CardEffectTypeIds.Support, CardEffectCategories.Support, amount, effect.damageType), () =>
        {
            _boss.TakeDamage(amount, effect.damageType);
        });
    }

    private void ResolveProtectionEffect(Player player, ProtectionCardEffect effect)
    {
        int amount = Evaluate(effect.protection, player);

        if (TryReusePreviousTarget(player, effect.targetMode, out Player previous))
        {
            CardEffectResolutionContext context = CreateContext(player, CardEffectTypeIds.Protection,
                CardEffectCategories.Protection, amount, targetMode: effect.targetMode.ToString(),
                selectedTargets: new[] { previous });
            Report(player, $"Protection: Player {previous.PlayerNumber}'s boss attack is reduced by {amount}.",
                context, () =>
            {
                if (!_boss.ReducePlayerAttackDamage(previous, amount))
                    context.Outcome = CardEffectResolutionOutcome.NoOp;
            });
            return;
        }

        string message = $"Protection: after closing this, choose a player to reduce their boss attack by {amount}.";
        _log(message);
        player.PauseForInteraction();
        _interaction.RequestProtectionTarget(effect, message);
    }

    private void ResolveLightningEffect(Player player, LightningCardEffect effect)
    {
        Report(player, $"Player {player.PlayerNumber} gains {effect.additionalActions} additional action(s).",
            CreateContext(player, CardEffectTypeIds.Lightning, CardEffectCategories.Utility, effect.additionalActions), () =>
        {
            player.AddActions(effect.additionalActions);
            player.MarkCardGrantedExtraAction(effect.additionalActions);
        });
    }

    private void ResolveHealEffect(Player player, HealCardEffect effect)
    {
        // Hero health is intentionally tracked on physical counters, not in the app.
        int amount = Evaluate(effect.healing, player);
        Report(player, $"{DescribeTargets(player, effect.targetMode)} recover {amount} health on their counter(s).",
            CreateContext(player, CardEffectTypeIds.Heal, CardEffectCategories.Support, amount,
                targetMode: effect.targetMode.ToString()));
    }

    private void ResolveDrawEffect(Player player, DrawCardEffect effect)
    {
        // Physical draw piles are handled by the players; the app only reports the instruction.
        int amount = Evaluate(effect.cardsToDraw, player);
        Report(player, $"{DescribeTargets(player, effect.targetMode)} draw {amount} card(s).",
            CreateContext(player, CardEffectTypeIds.Draw, CardEffectCategories.Utility, amount,
                targetMode: effect.targetMode.ToString()));
    }

    private void ResolveRemoveStatusEffect(Player player, RemoveStatusCardEffect effect)
    {
        int amount = Evaluate(effect.tokensToRemove, player);
        Report(player, $"{DescribeTargets(player, effect.targetMode)} may remove {amount} status token(s).",
            CreateContext(player, CardEffectTypeIds.RemoveStatus, CardEffectCategories.Utility, amount,
                targetMode: effect.targetMode.ToString()));
    }

    private void ResolveExtraTurnEffect(Player player, ExtraTurnCardEffect effect)
    {
        // ActivePlayer mode behaves exactly like Lightning: the acting player keeps the turn.
        if (effect.targetMode == TargetMode.ActivePlayer)
        {
            Report(player, $"Player {player.PlayerNumber} takes an additional action immediately.",
                CreateContext(player, CardEffectTypeIds.ExtraTurn, CardEffectCategories.Utility, 1,
                    targetMode: effect.targetMode.ToString(), selectedTargets: new[] { player }), () =>
            {
                player.AddActions(1);
                player.MarkCardGrantedExtraAction(1);
            });
            return;
        }

        if (TryReusePreviousTarget(player, effect.targetMode, out Player previous))
        {
            string message = $"Player {previous.PlayerNumber} takes an immediate turn.";
            _log(message);
            player.PauseForInteraction();
            _interaction.RequestExtraTurnTarget(effect, previous, message);
            return;
        }

        string prompt = "Choose a player to take an immediate turn (they may choose themselves).";
        _log(prompt);
        player.PauseForInteraction();
        _interaction.RequestExtraTurnTarget(effect, null, prompt);
    }

    private void ResolveCleanseAttackEffect(Player player, CleanseAttackCardEffect effect)
    {
        if (TryReusePreviousTarget(player, effect.targetMode, out Player previous))
        {
            CardEffectResolutionContext context = CreateContext(player, CardEffectTypeIds.CleanseAttack,
                CardEffectCategories.Protection, targetMode: effect.targetMode.ToString(),
                selectedTargets: new[] { previous });
            Report(player, $"Player {previous.PlayerNumber}'s boss attack loses its status effect.",
                context, () =>
            {
                if (!_boss.RemovePlayerAttackStatusEffect(previous))
                    context.Outcome = CardEffectResolutionOutcome.NoOp;
            });
            return;
        }

        string message = "Choose a player whose boss attack loses its status effect (damage is unchanged).";
        _log(message);
        player.PauseForInteraction();
        _interaction.RequestCleanseTarget(effect, message);
    }

    // PreviousTarget reuses the target from the prior effect on this card; falls back to
    // OnePlayer (prompt) when no target was chosen yet.
    private bool TryReusePreviousTarget(Player player, TargetMode mode, out Player target)
    {
        target = mode == TargetMode.PreviousTarget ? player.LastSelectedTarget : null;
        return target != null;
    }

    private void ResolveSpecialEffect(Player player, SpecialCardEffect effect)
    {
        Report(player, string.IsNullOrWhiteSpace(effect.description) ? "Special effect resolved." : effect.description,
            CreateContext(player, CardEffectTypeIds.Special, CardEffectCategories.Utility));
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

    // Reports an effect and pauses the player's queue until the popup is acknowledged.
    private CardEffectResolutionContext CreateContext(
        Player player,
        string effectType,
        string category,
        int? amount = null,
        DamageType? damageType = null,
        string targetMode = null,
        IReadOnlyList<Player> selectedTargets = null)
    {
        return new CardEffectResolutionContext
        {
            EffectType = effectType,
            Category = category,
            SourcePlayer = player,
            SelectedTargets = selectedTargets ?? new List<Player>(),
            Amount = amount,
            DamageType = damageType,
            TargetMode = targetMode,
            Outcome = CardEffectResolutionOutcome.Applied
        };
    }

    private void Report(Player player, string message, CardEffectResolutionContext context = null, Action onAcknowledge = null)
    {
        _log(message);
        _interaction.ShowMessage("Card Effect", message, () =>
        {
            onAcknowledge?.Invoke();
            NotifyEffectResolved(context);
        });
        player.PauseForInteraction();
    }
}
