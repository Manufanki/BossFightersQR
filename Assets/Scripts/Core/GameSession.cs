using System;
using System.Collections.Generic;

// One complete fight without any scene or UI: runs the 7-phase round loop, resolves cards,
// and exposes the events and dialogs a view needs. All blocking interactions (popups, player
// and shield selections) run through a single GameStepQueue.
public sealed class GameSession : ICardInteraction
{
    private readonly IReadOnlyList<Player> _players;
    private readonly PhaseStateMachine _phaseStateMachine;
    private readonly CardRegistry _cardRegistry;
    private readonly CardEffectResolver _cardEffectResolver;
    private readonly BossAbilitySystem _bossAbilitySystem;
    private readonly GameStepQueue _stepQueue;

    public GameDialogs Dialogs { get; } = new GameDialogs();

    public event Action<GamePhase> OnPhaseChanged;
    public event Action<int> OnRoundChanged;
    public event Action<string> OnActionLog;
    public event Action<Player> OnPlayerActionPerformed;
    public event Action<Player> OnCurrentPlayerChanged;
    public event Action<DamageType, int> OnAttackEffectExecuted;

    // Raised whenever the scan window may have changed; true re-arms a one-shot reader.
    public event Action<bool> OnScanWindowUpdated;

    public GamePhase CurrentPhase => _phaseStateMachine.CurrentPhase.PhaseId;
    public int Round => _phaseStateMachine.Round;
    public IReadOnlyList<Player> Players => _players;
    public Player CurrentPlayer { get; private set; }
    public BossController Boss { get; }
    public GameOutcome Outcome { get; private set; }
    public bool IsGameOver => Outcome != GameOutcome.None;

    // True while any queue step (popup or selection) is waiting for user interaction.
    public bool HasPendingSteps => _stepQueue.IsBusy;

    public bool WasAttackTypePlayedThisRound(DamageType type) =>
        _cardEffectResolver.WasAttackTypePlayedThisRound(type);

    public GameSession(GameSetup setup)
    {
        _players = setup.Players;
        _stepQueue = new GameStepQueue(this);
        _stepQueue.OnStepCompleted += UpdateScanWindow;
        _stepQueue.OnQueueEmptied += UpdateScanWindow;
        _stepQueue.OnQueueEmptied += CheckAutoAdvancePhase;

        _cardRegistry = new CardRegistry(setup.Cards);

        Boss = new BossController(setup.Random);
        if (setup.Boss != null)
            Boss.Initialize(setup.Boss);
        Boss.SetPlayers(_players);
        _bossAbilitySystem = new BossAbilitySystem(Boss, _players, () => CurrentPlayer, HandleBossTriggerDue, setup.Random);

        _cardEffectResolver = new CardEffectResolver(Boss, Log, this, setup.Random);
        _cardEffectResolver.OnAttackEffectExecuted += (type, amount) => OnAttackEffectExecuted?.Invoke(type, amount);

        Boss.OnHPChanged += (hp, maxHp) =>
        {
            Log($"Boss HP: {hp}/{maxHp}");
            if (Boss.IsDefeated)
                EndGame(GameOutcome.Victory);
        };
        Boss.OnShieldDestroyed += type => Log($"Boss {type} shield destroyed!");
        Boss.OnPoisonTokensChanged += tokens => Log($"Boss poison tokens: {tokens}");
        Boss.OnBossAttackPlanned += attack => Log($"Boss plans '{attack.Name}' on Player {attack.Target.PlayerNumber}: {attack.Damage} damage" +
            (attack.StatusEffect != StatusEffectType.None ? $" + {attack.StatusEffect}" : string.Empty));

        var phases = new List<IGamePhase>
        {
            new PlanningPhase(setup.PhaseInstructions.planning),
            new ShieldPhase(setup.PhaseInstructions.shield),
            new ActionPhase(_players, setup.ActionsPerPlayer, setup.PhaseInstructions.action),
            new AttackPhase(setup.PhaseInstructions.attack),
            new StatusPhase(setup.PhaseInstructions.status),
            new DropCardsPhase(setup.PhaseInstructions.dropCards),
            new DrawCardsPhase(setup.PhaseInstructions.drawCards)
        };

        _phaseStateMachine = new PhaseStateMachine(phases);
        _phaseStateMachine.OnPhaseEntered += HandlePhaseEntered;
        _phaseStateMachine.OnRoundChanged += HandleRoundChanged;
    }

    private void HandlePhaseEntered(IGamePhase phase)
    {
        if (phase.PhaseId == GamePhase.Action)
        {
            _cardEffectResolver.ResetRound();
        }

        OnPhaseChanged?.Invoke(phase.PhaseId);
    }

    private void ExecutePhaseBehaviour(GamePhase phase)
    {
        switch (phase)
        {
            case GamePhase.Planning:
                // 1. Any planning phase triggers appear first and apply on dismissal
                _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.Planning, Round);
                // 2. Boss plans attacks with any updated bonus
                _stepQueue.Enqueue(new ActionStep(() => Boss.PlanAttacks()));
                break;

            case GamePhase.Shield:
                // 1. Shields reset to starting values
                _stepQueue.Enqueue(new ActionStep(() => Boss.ResetShields()));
                // 2. Any shield phase triggers
                _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.Shield, Round);
                break;

            case GamePhase.Action:
                _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.Action, Round);
                break;

            case GamePhase.Attack:
                ExecuteAttackPhase();
                _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.Attack, Round);
                break;

            case GamePhase.Status:
                if (Boss.PoisonTokens > 0)
                {
                    int poison = Boss.PoisonTokens;
                    _stepQueue.Enqueue(new MessagePopupStep(
                        "Poison Damage",
                        $"Boss takes {poison} damage from poison.",
                        () => Boss.TickPoison()));
                }
                _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.Status, Round);
                break;

            case GamePhase.DropCards:
                _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.DropCards, Round);
                break;

            case GamePhase.DrawCards:
                _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.DrawCards, Round);
                break;
        }

        CheckAutoAdvancePhase();
        UpdateScanWindow();
    }

    private void ExecuteAttackPhase()
    {
        _stepQueue.Enqueue(new ActionStep(() => Boss.ExecutePlannedAttacks()));

        foreach (PlannedBossAttack attack in Boss.PlannedAttacks)
        {
            string attackMsg = attack.Damage > 0
                ? $"Player {attack.Target.PlayerNumber} takes {attack.Damage} damage" +
                  (attack.StatusEffect != StatusEffectType.None ? $" and gains {attack.StatusEffect} status." : ".")
                : $"Player {attack.Target.PlayerNumber} takes 0 damage (attack was protected).";

            _stepQueue.Enqueue(new MessagePopupStep($"Boss Attack: {attack.Name}", attackMsg));
        }
    }

    private void HandleBossTriggerDue(BossTrigger trigger)
    {
        Log($"Boss trigger: {trigger.triggerName}");
        PreparedBossTrigger prepared = null;
        _stepQueue.Enqueue(new MessagePopupStep(
            $"Boss: {trigger.triggerName}",
            () =>
            {
                prepared = _bossAbilitySystem.Prepare(trigger, Round);
                return prepared.Message;
            },
            () =>
            {
                Log(prepared.Summary);
                prepared.Apply();
            }));
        UpdateScanWindow();
    }

    private void HandleRoundChanged(int newRound)
    {
        OnRoundChanged?.Invoke(newRound);
    }

    public void Start()
    {
        _phaseStateMachine.Start(this);
    }

    // Call regularly (every frame); advances to the next phase once nothing is pending.
    public void Tick()
    {
        if (!IsGameOver && !Dialogs.HasActiveMessagePopup && !_stepQueue.IsBusy)
            _phaseStateMachine.Tick(this);
    }

    public void ShowPhasePopup(GamePhase phase, string instructionText)
    {
        Dialogs.RequestPhasePopup(phase, instructionText);
    }

    // Ends the fight: drops everything still pending and shows the result. Later card scans,
    // boss reactions and phase changes are ignored.
    private void EndGame(GameOutcome outcome)
    {
        if (IsGameOver)
            return;

        Outcome = outcome;
        _stepQueue.Close();
        Dialogs.CloseAll();
        string message = outcome == GameOutcome.Victory
            ? $"{Boss.BossName} is defeated in round {Round}. You win!"
            : $"The heroes were defeated by {Boss.BossName} in round {Round}.";
        Log(message);
        Dialogs.RequestMessage(outcome.ToString(), message);
        UpdateScanWindow();
    }

    public void DismissPhasePopup()
    {
        Dialogs.DismissPhasePopup();

        if (!IsGameOver && CurrentPhase != GamePhase.Action)
            ExecutePhaseBehaviour(CurrentPhase);
    }

    public void CompleteCurrentStep()
    {
        _stepQueue.CompleteCurrentStep();
    }

    public void ShowMessagePopup(string title, string message)
    {
        _stepQueue.Enqueue(new MessagePopupStep(title, message));
        UpdateScanWindow();
    }

    public void DismissMessagePopup()
    {
        Dialogs.DismissMessage();

        if (_stepQueue.CurrentStep is MessagePopupStep popupStep)
        {
            popupStep.OnDismissed();
            _stepQueue.CompleteCurrentStep();
        }

        CheckAutoAdvancePhase();
        UpdateScanWindow();
    }

    private void CheckAutoAdvancePhase()
    {
        if (!IsGameOver && !_stepQueue.IsBusy && !Dialogs.HasActivePhasePopup && !Dialogs.HasActiveMessagePopup)
        {
            if (_phaseStateMachine.CurrentPhase is PopupPhase popupPhase && popupPhase.PhaseId != GamePhase.Action)
            {
                popupPhase.Complete();
            }
        }
    }

    // ICardInteraction implementation
    void ICardInteraction.ShowMessage(CardResolution card, string title, string message, Action onDismissed)
    {
        _stepQueue.Enqueue(new MessagePopupStep(title, message, () =>
        {
            onDismissed?.Invoke();
            _cardEffectResolver.CompleteInteraction(card);
        }));
        UpdateScanWindow();
    }

    int ICardInteraction.CurrentRound => Round;

    int ICardInteraction.BossAttackAgainst(Player player)
    {
        PlannedBossAttack attack = player == null ? null : Boss.GetPlannedAttack(player);
        return attack?.Damage ?? 0;
    }

    void ICardInteraction.RequestProtectionTarget(CardResolution card, int amount, string prompt)
    {
        _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
        _stepQueue.Enqueue(new PlayerSelectionStep(target =>
        {
            card.SelectTarget(target);
            Boss.ReducePlayerAttackDamage(target, amount);
            Log($"Protection: Player {target.PlayerNumber}'s boss attack is reduced by {amount}.");
            _cardEffectResolver.CompleteInteraction(card);
        }));
        UpdateScanWindow();
    }

    void ICardInteraction.RequestExtraTurnTarget(CardResolution card, Player preselected, string prompt)
    {
        if (preselected != null)
        {
            _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt, () => BeginExtraTurn(card, preselected)));
        }
        else
        {
            _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
            _stepQueue.Enqueue(new PlayerSelectionStep(target => BeginExtraTurn(card, target)));
        }
        UpdateScanWindow();
    }

    void ICardInteraction.RequestCleanseTarget(CardResolution card, string prompt)
    {
        _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
        _stepQueue.Enqueue(new PlayerSelectionStep(target =>
        {
            card.SelectTarget(target);
            Boss.RemovePlayerAttackStatusEffect(target);
            Log($"Cleanse: Player {target.PlayerNumber}'s boss attack loses its status effect.");
            _cardEffectResolver.CompleteInteraction(card);
        }));
        UpdateScanWindow();
    }

    void ICardInteraction.RequestShieldTarget(CardResolution card, ShieldStrikeCardEffect effect, int amount, string prompt)
    {
        _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
        _stepQueue.Enqueue(new ShieldSelectionStep(type =>
        {
            if (effect.suppressShieldTrigger)
                Boss.DisarmShieldTrigger(type);

            int poison = _cardEffectResolver.Evaluate(effect.poisonOnBreak, card.Player);
            if (poison > 0)
                Boss.ArmShieldBreakPoison(type, poison);

            Boss.DamageShield(type, amount);
            Log($"Shield Strike: {type} shield reduced by {amount} to {Boss.GetShield(type)}" +
                (effect.suppressShieldTrigger ? " (trigger suppressed)" : string.Empty) +
                (poison > 0 ? $" (armed with {poison} poison on break)" : string.Empty) + ".");
            _cardEffectResolver.CompleteInteraction(card);
        }));
        UpdateScanWindow();
    }

    void ICardInteraction.GrantExtraActions(Player player, int count)
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.GrantExtraActions(player, count);
    }

    // The action is consumed only after all card popups, hit reactions, and shield breaks in
    // the queue are acknowledged.
    void ICardInteraction.OnCardFullyResolved(CardResolution card)
    {
        _stepQueue.Enqueue(new ActionStep(PerformPlayerAction));
    }

    public void SetCurrentPlayer(Player player)
    {
        if (CurrentPlayer == player)
            return;

        CurrentPlayer = player;
        OnCurrentPlayerChanged?.Invoke(player);
    }

    // The card stays paused until the target's turn is over; then its remaining effects resolve.
    private void BeginExtraTurn(CardResolution card, Player target)
    {
        card.SelectTarget(target);
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.BeginExtraTurn(this, target, () => _cardEffectResolver.CompleteInteraction(card));
        UpdateScanWindow();
    }

    // Called by the HUD when a shield icon is clicked while ShieldSelectionStep is active.
    public bool TrySelectShieldTarget(DamageType type)
    {
        if (_stepQueue.CurrentStep is ShieldSelectionStep selectionStep)
        {
            Dialogs.EndShieldSelection();
            selectionStep.Select(type);
            _stepQueue.CompleteCurrentStep();
            UpdateScanWindow();
            return true;
        }
        return false;
    }

    // Called by the HUD when a player panel is clicked.
    public void HandlePlayerPanelClicked(Player player)
    {
        if (Dialogs.IsStartPlayerSelectionActive)
        {
            TrySelectStartPlayer(player);
            return;
        }

        if (_stepQueue.CurrentStep is PlayerSelectionStep selectionStep)
        {
            Dialogs.EndPlayerSelection();
            selectionStep.Select(player);
            _stepQueue.CompleteCurrentStep();
            UpdateScanWindow();
        }
    }

    // Action phase entry: reset per-round card/selection state, then wait for a player
    // panel click to choose the starting player.
    public void BeginActionPhase(string startPlayerPrompt)
    {
        _stepQueue.Clear();
        SetCurrentPlayer(null);
        Dialogs.IsStartPlayerSelectionActive = true;
        ShowPhasePopup(GamePhase.Action, startPlayerPrompt);
        Dialogs.BeginPlayerSelection();
        UpdateScanWindow();
    }

    private void TrySelectStartPlayer(Player player)
    {
        if (player == null)
            return;

        Dialogs.IsStartPlayerSelectionActive = false;
        Dialogs.EndPlayerSelection();
        DismissPhasePopup();

        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.SetStartingPlayer(this, player);

        // Boss triggers of this phase fire once a player is active, so they can target them.
        ExecutePhaseBehaviour(GamePhase.Action);
    }

    // Consumes the current player's action once their card has fully resolved.
    private void PerformPlayerAction()
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
        {
            Player actingPlayer = CurrentPlayer;
            actionPhase.PerformAction(this);
            OnPlayerActionPerformed?.Invoke(actingPlayer);
        }
    }

    // Resolves a QR ID into a card and plays it only while actions are available.
    public bool UseCardByQrId(string qrId)
    {
        if (IsGameOver)
        {
            Log($"Card '{qrId}' ignored: the fight is over.");
            return false;
        }

        if (CurrentPhase != GamePhase.Action)
        {
            Log($"Card '{qrId}' ignored: cards can only be played during the Action phase.");
            return false;
        }

        if (_stepQueue.IsBusy)
        {
            Log($"Card '{qrId}' ignored: an interaction is still resolving.");
            return false;
        }

        // No active player until a start player is chosen; ignore scans until then.
        if (CurrentPlayer == null)
        {
            Log($"Card '{qrId}' ignored: no active player yet.");
            return false;
        }

        if (!_cardRegistry.TryGetCard(qrId, out CardData card))
        {
            Log($"No card registered for QR ID '{qrId}'.");
            ShowMessagePopup("Card Not Found", $"No card is registered for QR ID '{qrId}'.");
            return false;
        }

        if (!CanCurrentPlayerUseCard(card))
        {
            string message = $"Player {CurrentPlayer.PlayerNumber} is {CurrentPlayer.HeroType} {CurrentPlayer.ClassType}, " +
                $"but '{card.cardName}' requires {card.heroType} {card.classType}.";
            Log($"Card '{card.cardName}' cannot be played: {message}");
            ShowMessagePopup("Card Cannot Be Played", message);
            return false;
        }

        UpdateScanWindow();
        _cardEffectResolver.Resolve(CurrentPlayer, card);
        return true;
    }

    private void UpdateScanWindow()
    {
        OnScanWindowUpdated?.Invoke(CanScanCard);
    }

    public bool CanScanCard => !IsGameOver
        && !_stepQueue.IsBusy
        && !Dialogs.HasActivePhasePopup
        && !Dialogs.HasActiveMessagePopup
        && CurrentPhase == GamePhase.Action
        && CurrentPlayer != null;

    private bool CanCurrentPlayerUseCard(CardData card)
    {
        // All works both ways: a card marked All fits every player, and a player marked
        // All can use every card regardless of its hero/class restriction.
        bool matchingHero = card.heroType == HeroType.All || CurrentPlayer.HeroType == HeroType.All
            || card.heroType == CurrentPlayer.HeroType;
        bool matchingClass = card.classType == ClassType.All || CurrentPlayer.ClassType == ClassType.All
            || card.classType == CurrentPlayer.ClassType;
        return matchingHero && matchingClass;
    }

    public void Log(string message)
    {
        OnActionLog?.Invoke(message);
    }
}
