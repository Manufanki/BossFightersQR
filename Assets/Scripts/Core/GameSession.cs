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
    public event Action<GameOutcome> OnGameEnded;
    public event Action<Player> OnCurrentPlayerChanged;
    public event Action<DamageType, int> OnAttackEffectExecuted;

    // Raised whenever the scan window may have changed; true re-arms a one-shot reader.
    public event Action<bool> OnScanWindowUpdated;

    public GamePhase CurrentPhase => _phaseStateMachine.CurrentPhase.PhaseId;
    public int Round => _phaseStateMachine.Round;
    public IReadOnlyList<Player> Players => _players;
    public Player CurrentPlayer { get; private set; }
    public BossController Boss { get; }
    public HeroTracker Heroes { get; }
    public GameOutcome Outcome { get; private set; }
    public bool IsGameOver => Outcome != GameOutcome.None;

    // True from the moment the boss has planned its round until its attacks are over. Only then
    // the shields and planned attacks mean something to the players.
    public bool IsPlanVisible { get; private set; }
    public event Action OnPlanVisibilityChanged;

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
            Boss.Initialize(setup.Boss, setup.Difficulty);
        Boss.SetPlayers(_players);
        Heroes = new HeroTracker(_players, setup.TrackHeroes);
        Heroes.OnHeroDefeated += _ => EndGame(GameOutcome.Defeat);
        _bossAbilitySystem = new BossAbilitySystem(Boss, Heroes, () => CurrentPlayer, () => Round, HandleBossTriggerDue, setup.Random);

        _cardEffectResolver = new CardEffectResolver(Boss, Heroes, Log, this, setup.Random);
        _cardEffectResolver.OnAttackEffectExecuted += (type, amount) => OnAttackEffectExecuted?.Invoke(type, amount);

        Boss.OnHPChanged += (hp, maxHp) =>
        {
            Log($"Boss HP: {hp}/{maxHp}");
            if (Boss.IsDefeated)
                EndGame(GameOutcome.Victory);
        };
        Boss.OnShieldDestroyed += type => Log($"Boss {type} shield destroyed!");
        Boss.OnPoisonTokensChanged += tokens => Log($"Boss poison tokens: {tokens}");
        Boss.OnBossAttackPlanned += attack => Log($"Boss plans '{attack.Name}' on {attack.Target.DisplayName}: {attack.Damage} damage" +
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
        _phaseStateMachine.OnPhaseEntered += phase =>
        {
            // The attacks are over; the next plan follows in phase 1.
            if (phase.PhaseId == GamePhase.Status)
                SetPlanVisible(false);
            OnPhaseChanged?.Invoke(phase.PhaseId);
        };
        _phaseStateMachine.OnRoundChanged += round => OnRoundChanged?.Invoke(round);
    }

    private void ExecuteCurrentPhase()
    {
        _phaseStateMachine.CurrentPhase.Execute(this);
        CheckAutoAdvancePhase();
        UpdateScanWindow();
    }

    internal void SetPlanVisible(bool visible)
    {
        IsPlanVisible = visible;
        OnPlanVisibilityChanged?.Invoke();
    }

    // Phases report to the boss triggers and queue their popups through these two methods.
    internal void RaisePhaseTriggers(GamePhase phase) => _bossAbilitySystem.Raise(new PhaseEnteredEvent(phase));

    internal void Enqueue(IGameStep step)
    {
        _stepQueue.Enqueue(step);
        UpdateScanWindow();
    }

    private void HandleBossTriggerDue(BossTrigger trigger)
    {
        Log($"Boss trigger: {trigger.triggerName}");
        PreparedBossTrigger prepared = null;
        _stepQueue.Enqueue(new MessagePopupStep(
            trigger.triggerName,
            () =>
            {
                prepared = _bossAbilitySystem.Prepare(trigger);
                return prepared.Message;
            },
            () =>
            {
                Log(prepared.Summary);
                prepared.Apply();
            }));
        UpdateScanWindow();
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

    // Without automatic tracking only the players know when a hero is defeated. With it, this
    // still ends a fight the players give up.
    public void ReportDefeat() => EndGame(GameOutcome.Defeat);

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
            ? $"{Boss.BossName} ist in Runde {Round} besiegt. Ihr habt gewonnen!"
            : $"{Boss.BossName} hat euch in Runde {Round} besiegt.";
        Log(message);
        Dialogs.RequestMessage(outcome == GameOutcome.Victory ? "Sieg!" : "Niederlage", message);
        OnGameEnded?.Invoke(outcome);
        UpdateScanWindow();
    }

    public void DismissPhasePopup()
    {
        Dialogs.DismissPhasePopup();

        if (!IsGameOver && CurrentPhase != GamePhase.Action)
            ExecuteCurrentPhase();
    }

    public void CompleteCurrentStep()
    {
        _stepQueue.CompleteCurrentStep();
    }

    public void ShowMessagePopup(string title, string message)
    {
        Enqueue(new MessagePopupStep(title, message));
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
            _phaseStateMachine.CurrentPhase.OnIdle();
    }

    // ICardInteraction implementation
    int ICardInteraction.CurrentRound => Round;

    void ICardInteraction.ShowMessage(string title, string message, Action onDismissed) =>
        Enqueue(new MessagePopupStep(title, message, onDismissed));

    void ICardInteraction.SelectPlayer(Action<Player> onSelected, Func<Player, bool> canSelect) =>
        Enqueue(new PlayerSelectionStep(onSelected, canSelect));

    void ICardInteraction.SelectShield(Action<ShieldType> onSelected) =>
        Enqueue(new ShieldSelectionStep(onSelected));

    void ICardInteraction.GrantExtraActions(Player player, int count)
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.GrantExtraActions(player, count);
    }

    void ICardInteraction.BeginExtraTurn(Player target, Action onFinished)
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.BeginExtraTurn(this, target, onFinished);
        UpdateScanWindow();
    }

    public void SetCurrentPlayer(Player player)
    {
        if (CurrentPlayer == player)
            return;

        CurrentPlayer = player;
        OnCurrentPlayerChanged?.Invoke(player);
    }

    // Called by the HUD when a shield icon is clicked while ShieldSelectionStep is active.
    public bool TrySelectShieldTarget(ShieldType type)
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

        if (_stepQueue.CurrentStep is PlayerSelectionStep selectionStep && selectionStep.CanSelect(player))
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
        _cardEffectResolver.ResetRound();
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

        ExecuteCurrentPhase();
    }

    // Consumes the current player's action once their card has fully resolved.
    private void PerformPlayerAction()
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
        {
            actionPhase.PerformAction(this);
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
            ShowMessagePopup("Unbekannte Karte", $"Zu diesem QR-Code gibt es keine Karte: {qrId}");
            return false;
        }

        if (!CanCurrentPlayerUseCard(card))
        {
            string message = $"Die Karte ist nur für {GameText.GetName(card.heroType, card.classType)}, " +
                $"nicht für {CurrentPlayer.DisplayName}.";
            Log($"Card '{card.cardName}' cannot be played: {message}");
            ShowMessagePopup("Karte passt nicht", message);
            return false;
        }

        UpdateScanWindow();

        // The action is consumed only after all card popups, hit reactions, and shield breaks
        // in the queue are acknowledged.
        _cardEffectResolver.Resolve(CurrentPlayer, card, () => _stepQueue.Enqueue(new ActionStep(PerformPlayerAction)));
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
