using System;
using System.Collections.Generic;
using UnityEngine;

// Orchestrates the 7-phase round loop: wires boss, cards, QR scanning, and dialogs
// together and exposes events the UI reacts to. Uses a single unified GameStepQueue
// for all blocking user interactions (message popups, player & shield selections).
public class GameManager : MonoBehaviour, ICardInteraction
{
    public static BossDefinition PendingBossDefinition { get; set; }
    public static Texture2D PendingBossImage { get; set; }
    public static bool SkipBossMenuOnce { get; set; }

    [SerializeField] private int actionsPerPlayer = 3;
    [SerializeField] private List<Player> players = new List<Player>
    {
        new Player(1),
        new Player(2),
        new Player(3),
        new Player(4)
    };
    [SerializeField] private BossDefinitionAsset bossDefinitionAsset;
    [SerializeField] private BossData bossData;
    [SerializeField] private CardDatabase cardDatabase;
    [SerializeField] private QRCodeReader qrCodeReader;
    [SerializeField] private PhaseInstructions phaseInstructions = new PhaseInstructions();

    private PhaseStateMachine _phaseStateMachine;
    private CardRegistry _cardRegistry;
    private CardEffectResolver _cardEffectResolver;
    private BossAbilitySystem _bossAbilitySystem;
    private GameStepQueue _stepQueue;
    private bool _ownsBossImage;

    public GameDialogs Dialogs { get; } = new GameDialogs();

    public event Action<GamePhase> OnPhaseChanged;
    public event Action<int> OnRoundChanged;
    public event Action<string> OnActionLog;
    public event Action<Player> OnPlayerActionPerformed;
    public event Action<Player> OnCurrentPlayerChanged;
    public event Action<DamageType, int> OnAttackEffectExecuted;

    public GamePhase CurrentPhase => _phaseStateMachine.CurrentPhase.PhaseId;
    public int Round => _phaseStateMachine.Round;
    public int PlayerCount => players.Count;
    public IReadOnlyList<Player> Players => players;
    public Player CurrentPlayer { get; private set; }
    public BossController Boss { get; private set; } = new BossController();
    public Texture2D BossImage { get; private set; }

    // True while any queue step (popup or selection) is waiting for user interaction.
    public bool HasPendingSteps => _stepQueue != null && _stepQueue.IsBusy;
    public bool HasPendingBossTriggers => HasPendingSteps;

    public bool WasAttackTypePlayedThisRound(DamageType type) =>
        _cardEffectResolver != null && _cardEffectResolver.WasAttackTypePlayedThisRound(type);

    private void Awake()
    {
        _stepQueue = new GameStepQueue(this);
        _stepQueue.OnStepCompleted += UpdateQrScanningState;
        _stepQueue.OnQueueEmptied += UpdateQrScanningState;
        _stepQueue.OnQueueEmptied += CheckAutoAdvancePhase;

        _cardRegistry = new CardRegistry(cardDatabase);

        if (qrCodeReader == null && !ServiceLocator.ForSceneOf(this).TryGet(out qrCodeReader))
            qrCodeReader = null;

        if (qrCodeReader != null)
            qrCodeReader.OnQRCodeScanned += HandleQRCodeScanned;
        else
            Debug.LogWarning("[GameManager] No QRCodeReader found; cards can only be played through test controls.");

        if (PendingBossDefinition != null)
        {
            Boss.Initialize(BossDefinitionSerializer.Clone(PendingBossDefinition));
            BossImage = PendingBossImage;
            _ownsBossImage = BossImage != null;
            PendingBossDefinition = null;
            PendingBossImage = null;
        }
        else if (bossDefinitionAsset != null)
        {
            Boss.Initialize(bossDefinitionAsset.CreateRuntimeCopy());
            BossImage = bossDefinitionAsset.editorImage;
        }
        else if (bossData != null)
            Boss.Initialize(bossData);
        else
            Debug.LogWarning("[GameManager] No boss definition assigned; boss will remain uninitialized.");

        Boss.SetPlayers(players);
        _bossAbilitySystem = new BossAbilitySystem(Boss, players, () => CurrentPlayer, HandleBossTriggerDue);

        _cardEffectResolver = new CardEffectResolver(Boss, Log, this);
        _cardEffectResolver.OnAttackEffectExecuted += (type, amount) => OnAttackEffectExecuted?.Invoke(type, amount);
        _cardEffectResolver.OnEffectResolved += _bossAbilitySystem.HandleCardEffectResolved;

        Boss.OnHPChanged += (hp, maxHp) =>
        {
            Log($"Boss HP: {hp}/{maxHp}");
            if (Boss.IsDefeated)
                Log("Boss defeated! Game over.");
        };
        Boss.OnShieldDestroyed += type => Log($"Boss {type} shield destroyed!");
        Boss.OnPoisonTokensChanged += tokens => Log($"Boss poison tokens: {tokens}");
        Boss.OnBossAttackPlanned += attack => Log($"Boss plans '{attack.Name}' on Player {attack.Target.PlayerNumber}: {attack.Damage} damage" +
            (attack.StatusEffect != StatusEffectType.None ? $" + {attack.StatusEffect}" : string.Empty));

        var phases = new List<IGamePhase>
        {
            new PlanningPhase(phaseInstructions.planning),
            new ShieldPhase(phaseInstructions.shield),
            new ActionPhase(players, actionsPerPlayer, phaseInstructions.action),
            new AttackPhase(phaseInstructions.attack),
            new StatusPhase(phaseInstructions.status),
            new DropCardsPhase(phaseInstructions.dropCards),
            new DrawCardsPhase(phaseInstructions.drawCards)
        };

        _phaseStateMachine = new PhaseStateMachine(phases);
        _phaseStateMachine.OnPhaseEntered += HandlePhaseEntered;
        _phaseStateMachine.OnRoundChanged += HandleRoundChanged;
    }

    private void OnDestroy()
    {
        if (qrCodeReader != null)
            qrCodeReader.OnQRCodeScanned -= HandleQRCodeScanned;
            if (_ownsBossImage && BossImage != null)
                Destroy(BossImage);
    }

    private void HandleQRCodeScanned(string qrId)
    {
        UseCardByQrId(qrId);
    }

    private void HandlePhaseEntered(IGamePhase phase)
    {
        if (phase.PhaseId == GamePhase.Action)
        {
            _cardEffectResolver.ResetRound();
            _bossAbilitySystem.ResetRound();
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
        UpdateQrScanningState();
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

    private void HandleBossTriggerDue(BossRuleDefinition rule)
    {
        Log($"Boss rule: {rule.name}");
        _stepQueue.Enqueue(new MessagePopupStep(
            $"Boss: {rule.name}",
            _bossAbilitySystem.DescribeRule(rule),
            () => _bossAbilitySystem.ApplyEffects(rule, Round, Log)));
        UpdateQrScanningState();
    }

    private void HandleRoundChanged(int newRound)
    {
        OnRoundChanged?.Invoke(newRound);
    }

    private void Start()
    {
        _phaseStateMachine.Start(this);
    }

    private void Update()
    {
        if (!Dialogs.HasActiveMessagePopup && !_stepQueue.IsBusy)
            _phaseStateMachine.Tick(this);
    }

    // Called by UI (e.g. a "Next Phase" button) to end the current DropCards/DrawCards phase.
    public void CompleteManualPhase()
    {
        if (_phaseStateMachine.CurrentPhase is PopupPhase popupPhase)
            popupPhase.CompleteWhenIdle(this);
        else
            Log($"CompleteManualPhase() ignored: {CurrentPhase} must finish through its own game logic.");
    }

    public void ShowPhasePopup(GamePhase phase, string instructionText)
    {
        Dialogs.RequestPhasePopup(phase, instructionText);
    }

    public void DismissPhasePopup()
    {
        Dialogs.DismissPhasePopup();

        if (CurrentPhase != GamePhase.Action)
            ExecutePhaseBehaviour(CurrentPhase);
    }

    public void CompleteCurrentStep()
    {
        _stepQueue.CompleteCurrentStep();
    }

    public void ShowMessagePopup(string title, string message)
    {
        _stepQueue.Enqueue(new MessagePopupStep(title, message));
        UpdateQrScanningState();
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
        UpdateQrScanningState();
    }

    private void CheckAutoAdvancePhase()
    {
        if (!_stepQueue.IsBusy && !Dialogs.HasActivePhasePopup && !Dialogs.HasActiveMessagePopup)
        {
            if (_phaseStateMachine.CurrentPhase is PopupPhase popupPhase && popupPhase.PhaseId != GamePhase.Action)
            {
                popupPhase.Complete();
            }
        }
    }

    // ICardInteraction implementation
    void ICardInteraction.ShowMessage(string title, string message, Action onDismissed)
    {
        _stepQueue.Enqueue(new MessagePopupStep(title, message, () =>
        {
            onDismissed?.Invoke();
            _cardEffectResolver.CompleteInteraction(CurrentPlayer);
        }));
        UpdateQrScanningState();
    }

    int ICardInteraction.CurrentRound => Round;

    int ICardInteraction.BossAttackAgainst(Player player)
    {
        PlannedBossAttack attack = player == null ? null : Boss.GetPlannedAttack(player);
        return attack?.Damage ?? 0;
    }

    void ICardInteraction.RequestProtectionTarget(ProtectionCardEffect effect, string prompt)
    {
        _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
        _stepQueue.Enqueue(new PlayerSelectionStep(target =>
        {
            CurrentPlayer.SelectTarget(target);
            int amount = effect.protection.Evaluate(Round, BossAttackAgainstCurrentPlayer());
            bool applied = Boss.ReducePlayerAttackDamage(target, amount);
            Log($"Protection: Player {target.PlayerNumber}'s boss attack is reduced by {amount}.");
            _cardEffectResolver.NotifyEffectResolved(new CardEffectResolutionContext
            {
                EffectType = CardEffectTypeIds.Protection,
                Category = CardEffectCategories.Protection,
                SourcePlayer = CurrentPlayer,
                SelectedTargets = new[] { target },
                Amount = amount,
                TargetMode = effect.targetMode.ToString(),
                Outcome = applied ? CardEffectResolutionOutcome.Applied : CardEffectResolutionOutcome.NoOp
            });
            _cardEffectResolver.CompleteInteraction(CurrentPlayer);
        }));
        UpdateQrScanningState();
    }

    void ICardInteraction.RequestExtraTurnTarget(ExtraTurnCardEffect effect, Player preselected, string prompt)
    {
        if (preselected != null)
        {
            _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt, () => ApplyExtraTurnTarget(effect, preselected)));
        }
        else
        {
            _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
            _stepQueue.Enqueue(new PlayerSelectionStep(target => ApplyExtraTurnTarget(effect, target)));
        }
        UpdateQrScanningState();
    }

    void ICardInteraction.RequestCleanseTarget(CleanseAttackCardEffect effect, string prompt)
    {
        _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
        _stepQueue.Enqueue(new PlayerSelectionStep(target =>
        {
            CurrentPlayer.SelectTarget(target);
            bool applied = Boss.RemovePlayerAttackStatusEffect(target);
            Log($"Cleanse: Player {target.PlayerNumber}'s boss attack loses its status effect.");
            _cardEffectResolver.NotifyEffectResolved(new CardEffectResolutionContext
            {
                EffectType = CardEffectTypeIds.CleanseAttack,
                Category = CardEffectCategories.Protection,
                SourcePlayer = CurrentPlayer,
                SelectedTargets = new[] { target },
                TargetMode = effect.targetMode.ToString(),
                Outcome = applied ? CardEffectResolutionOutcome.Applied : CardEffectResolutionOutcome.NoOp
            });
            _cardEffectResolver.CompleteInteraction(CurrentPlayer);
        }));
        UpdateQrScanningState();
    }

    void ICardInteraction.RequestShieldTarget(ShieldStrikeCardEffect effect, string prompt)
    {
        _stepQueue.Enqueue(new MessagePopupStep("Card Effect", prompt));
        _stepQueue.Enqueue(new ShieldSelectionStep(type =>
        {
            if (effect.suppressShieldTrigger)
                Boss.DisarmShieldTrigger(type);

            int poison = effect.poisonOnBreak.Evaluate(Round, BossAttackAgainstCurrentPlayer());
            if (poison > 0)
                Boss.ArmShieldBreakPoison(type, poison);

            int amount = effect.damage.Evaluate(Round, BossAttackAgainstCurrentPlayer());
            Boss.DamageShield(type, amount);
            Log($"Shield Strike: {type} shield reduced by {amount} to {Boss.GetShield(type)}" +
                (effect.suppressShieldTrigger ? " (trigger suppressed)" : string.Empty) +
                (poison > 0 ? $" (armed with {poison} poison on break)" : string.Empty) + ".");
            _cardEffectResolver.NotifyEffectResolved(new CardEffectResolutionContext
            {
                EffectType = CardEffectTypeIds.ShieldStrike,
                Category = CardEffectCategories.Attack,
                SourcePlayer = CurrentPlayer,
                Amount = amount,
                ShieldType = type,
                Outcome = CardEffectResolutionOutcome.Applied
            });
            _cardEffectResolver.CompleteInteraction(CurrentPlayer);
        }));
        UpdateQrScanningState();
    }

    void ICardInteraction.OnCardFullyResolved(Player player) => HandleCardResolved(player);

    public void SetCurrentPlayer(Player player)
    {
        if (CurrentPlayer == player)
            return;

        CurrentPlayer = player;
        OnCurrentPlayerChanged?.Invoke(player);
    }

    private int BossAttackAgainstCurrentPlayer()
    {
        PlannedBossAttack attack = CurrentPlayer == null ? null : Boss.GetPlannedAttack(CurrentPlayer);
        return attack?.Damage ?? 0;
    }

    private void ApplyExtraTurnTarget(ExtraTurnCardEffect effect, Player target)
    {
        Player sourcePlayer = CurrentPlayer;
        CurrentPlayer.SelectTarget(target);
        Log($"Extra Turn: Player {target.PlayerNumber} takes an immediate turn.");
        _cardEffectResolver.NotifyEffectResolved(new CardEffectResolutionContext
        {
            EffectType = CardEffectTypeIds.ExtraTurn,
            Category = CardEffectCategories.Utility,
            SourcePlayer = sourcePlayer,
            SelectedTargets = new[] { target },
            Amount = 1,
            TargetMode = effect.targetMode.ToString(),
            Outcome = CardEffectResolutionOutcome.Applied
        });
        GrantInstantTurn(target, sourcePlayer);
        UpdateQrScanningState();
    }

    // Called by the HUD when a shield icon is clicked while ShieldSelectionStep is active.
    public bool TrySelectShieldTarget(DamageType type)
    {
        if (_stepQueue.CurrentStep is ShieldSelectionStep selectionStep)
        {
            Dialogs.EndShieldSelection();
            selectionStep.Select(type);
            _stepQueue.CompleteCurrentStep();
            UpdateQrScanningState();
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
            UpdateQrScanningState();
        }
    }

    // Action phase entry: reset per-round card/selection state, then wait for a player
    // panel click to choose the starting player.
    public void BeginActionPhase(string startPlayerPrompt)
    {
        _stepQueue.Clear();
        Dialogs.IsStartPlayerSelectionActive = true;
        ShowPhasePopup(GamePhase.Action, startPlayerPrompt);
        Dialogs.BeginPlayerSelection();
        UpdateQrScanningState();
    }

    private void TrySelectStartPlayer(Player player)
    {
        if (player == null)
            return;

        Dialogs.IsStartPlayerSelectionActive = false;
        Dialogs.EndPlayerSelection();
        DismissPhasePopup();

        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
        {
            actionPhase.SetStartingPlayer(this, player);
            _bossAbilitySystem.EvaluatePhaseEntry(GamePhase.Action, Round);
        }

        UpdateQrScanningState();
    }

    // Called once per scanned card (or a temporary "Use Action" button) to consume the current
    // player's action during the Action Phase and pass the turn to the next player.
    public void PerformPlayerAction()
    {
        PerformPlayerAction(false);
    }

    public void PerformPlayerAction(bool grantExtraAction)
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
        {
            Player actingPlayer = CurrentPlayer;
            actionPhase.PerformAction(this, grantExtraAction);
            OnPlayerActionPerformed?.Invoke(actingPlayer);
        }
        else
            Log($"PerformPlayerAction() ignored: {CurrentPhase} is not the Action phase.");
    }

    // Resolves a QR ID into a card and plays it only while actions are available.
    public bool UseCardByQrId(string qrId)
    {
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

        UpdateQrScanningState();
        _cardEffectResolver.Resolve(CurrentPlayer, card);
        return true;
    }

    private void HandleCardResolved(Player player)
    {
        // Interruption handling (Extra Turn cards)
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase && actionPhase.IsInterruptionActive)
        {
            if (player == actionPhase.InterruptionTarget)
            {
                // The target's granted action is consumed by CompleteInterruption. Resume the
                // source card so its remaining effects and normal action completion can run.
                _stepQueue.Enqueue(new ActionStep(() =>
                {
                    Player source = actionPhase.InterruptionSource;
                    actionPhase.CompleteInterruption(this);
                    _cardEffectResolver.CompleteInteraction(source);
                }));
                return;
            }
            else
            {
                // The source player just finished resolving the Extra Turn card that started the interruption.
                // Consume the source player's action, while control stays on the interruption target.
                _stepQueue.Enqueue(new ActionStep(() =>
                {
                    player.UseAction();
                    Log($"Player {player.PlayerNumber} used an action to grant an extra turn ({player.ActionsRemaining} left).");
                    OnPlayerActionPerformed?.Invoke(player);
                }));
                return;
            }
        }

        // Defer turn consumption & switching to the next player until all card popups,
        // hit reactions, and shield breaks in the queue are completely acknowledged.
        _stepQueue.Enqueue(new ActionStep(() =>
        {
            PerformPlayerAction(player.ExtraActionsGrantedByCard > 0);
        }));
    }

    private void UpdateQrScanningState()
    {
        if (qrCodeReader != null)
        {
            bool canScan = _stepQueue != null
                && !_stepQueue.IsBusy
                && !Dialogs.HasActivePhasePopup
                && !Dialogs.HasActiveMessagePopup
                && CurrentPhase == GamePhase.Action
                && CurrentPlayer != null;
            qrCodeReader.SetScanningEnabled(canScan);
        }
    }

    private void GrantInstantTurn(Player target, Player sourcePlayer)
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.BeginInterruption(this, target, sourcePlayer);
        else
            SetCurrentPlayer(target);
    }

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
        Debug.Log($"[GameManager] {message}");
        OnActionLog?.Invoke(message);
    }
}
