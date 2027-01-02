using System;
using System.Collections.Generic;
using System.Linq;

// One complete fight without any scene or UI: runs the 7-phase round loop, resolves cards,
// and exposes the events and dialogs a view needs. All blocking interactions (popups, player
// and shield selections) run through a single GameStepQueue.
public sealed class GameSession : ICardInteraction, IBossInteraction
{
    private readonly IReadOnlyList<Player> _players;
    private readonly PhaseStateMachine _phaseStateMachine;
    private readonly CardRegistry _cardRegistry;
    private readonly CardRegistry _missingCards;
    private readonly CardRegistry _lockedItems;
    private readonly CardEffectResolver _cardEffectResolver;
    private readonly BossAbilitySystem _bossAbilitySystem;
    private readonly GameStepQueue _stepQueue;
    private bool _isBossReturning;
    private bool _isPhasePopupSkipped;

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

    // The virtual cards of the heroes, or null if all of them play with real ones.
    public VirtualTable Table { get; }
    public bool UsesVirtualCards(Player player) => Table != null && Table.MovesCardsOf(player);
    public bool HasPrintedCards => _players.Any(player => !UsesVirtualCards(player));
    public GameOutcome Outcome { get; private set; }
    // Can be changed in the middle of a fight. An open message stays.
    public bool OnlyNecessaryMessages { get; set; }
    public bool IsGameOver => Outcome != GameOutcome.None;

    // True from the moment the boss has planned its round until its attacks are over. Only then
    // the shields and planned attacks mean something to the players.
    public bool IsPlanVisible { get; private set; }
    public event Action OnPlanVisibilityChanged;

    // True while any queue step (popup or selection) is waiting for user interaction.
    public bool HasPendingSteps => _stepQueue.IsBusy;

    // True if the next card does not come from the hand.
    public bool IsNextCardFromPile => NextPlay.IsFromPile;
    internal CardPlay NextPlay => _phaseStateMachine.CurrentPhase is ActionPhase actionPhase ? actionPhase.NextPlay : default;

    public bool WasAttackTypePlayedThisRound(DamageType type) =>
        _cardEffectResolver.WasAttackTypePlayedThisRound(type);

    public GameSession(GameSetup setup)
    {
        _players = setup.Players;
        OnlyNecessaryMessages = setup.OnlyNecessaryMessages;
        _stepQueue = new GameStepQueue(this);
        _stepQueue.OnStepCompleted += UpdateScanWindow;
        _stepQueue.OnQueueEmptied += UpdateScanWindow;
        _stepQueue.OnQueueEmptied += CheckAutoAdvancePhase;

        _cardRegistry = new CardRegistry(setup.Cards);
        _missingCards = new CardRegistry(setup.MissingCards);
        _lockedItems = new CardRegistry(setup.LockedItems);

        Boss = new BossController(setup.Random);
        // The health of the boss depends on the size of the group.
        Boss.SetPlayers(_players);
        if (setup.Boss != null)
            Boss.Initialize(setup.Boss, setup.Difficulty);
        Heroes = new HeroTracker(_players, setup.TrackHeroes,
            new CurseDeck(setup.Curses, CurseDeck.GetHighestStars(setup.Boss != null ? setup.Boss.rank : 0), setup.Random))
        {
            CardTable = setup.CardTable
        };
        Table = setup.CardTable as VirtualTable;
        Heroes.OnHeroDefeated += _ => EndGame(GameOutcome.Defeat);
        Heroes.OnPreventableDamage = AskToPreventDamage;
        Heroes.OnHealthLost += HandleHealthLost;
        _bossAbilitySystem = new BossAbilitySystem(Boss, Heroes, () => CurrentPlayer, () => Round, HandleBossTriggerDue,
            HandleBossTriggerPrevented, this, setup.Random);

        _cardEffectResolver = new CardEffectResolver(Boss, Heroes, Log, this, setup.Random);
        _cardEffectResolver.OnAttackEffectExecuted += (type, amount) => OnAttackEffectExecuted?.Invoke(type, amount);

        Boss.OnHPChanged += (hp, maxHp) =>
        {
            Log($"Boss HP: {hp}/{maxHp}");
            HandleBossHealthChanged();
        };
        Boss.OnHitIgnored += type => _stepQueue.EnqueueNext(new MessagePopupStep(Boss.BossName,
            Texts.Format($"{GameText.GetPrefix(type)}angriffe erreichen den Boss gerade nicht.")));
        Boss.OnShieldDestroyed += (type, mark) => Log($"Boss {type} shield destroyed!");
        Boss.OnShieldBroken += HandleShieldBroken;
        Boss.OnPoisonTokensChanged += tokens => Log($"Boss poison tokens: {tokens}");
        Boss.OnBossAttackPlanned += attack => Log($"Boss plans '{attack.Name}' on {attack.Target.DisplayName}: {attack.Damage} damage" +
            (attack.StatusEffect != StatusEffectType.None ? $" + {attack.StatusEffect}" : string.Empty));

        var phases = new List<IGamePhase>
        {
            new PlanningPhase(Texts.Get(setup.PhaseInstructions.planning)),
            new ShieldPhase(Texts.Get(setup.PhaseInstructions.shield)),
            new ActionPhase(_players, setup.ActionsPerPlayer, Texts.Get(setup.PhaseInstructions.action)),
            new AttackPhase(Texts.Get(setup.PhaseInstructions.attack)),
            new StatusPhase(Texts.Get(setup.PhaseInstructions.status)),
            new DropCardsPhase(Texts.Get(setup.PhaseInstructions.dropCards)),
            new DrawCardsPhase(Texts.Get(setup.PhaseInstructions.drawCards), Texts.Get(setup.PhaseInstructions.status), Texts.Get(setup.PhaseInstructions.dropCards))
        };

        _phaseStateMachine = new PhaseStateMachine(phases);
        _phaseStateMachine.OnPhaseEntered += phase =>
        {
            // The attacks are over; the next plan follows in phase 1.
            if (phase.PhaseId == GamePhase.Status)
            {
                Boss.FinishAttacks();
                SetPlanVisible(false);
            }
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
    public bool MayFire(BossTrigger trigger, Player hero) => _bossAbilitySystem.MayFire(trigger, hero);
    internal void RaisePhaseTriggers(GamePhase phase) => _bossAbilitySystem.Raise(new PhaseEnteredEvent(phase));

    internal void Enqueue(IGameStep step)
    {
        _stepQueue.Enqueue(step);
        UpdateScanWindow();
    }

    // Before everything that already waits.
    internal void EnqueueNext(IGameStep step)
    {
        _stepQueue.EnqueueNext(step);
        UpdateScanWindow();
    }

    // Without health the boss is defeated, unless one of its abilities brings it back.
    private void HandleBossHealthChanged()
    {
        if (!Boss.IsDefeated)
        {
            _bossAbilitySystem.Raise(new BossHealthChangedEvent());
            return;
        }
        if (_isBossReturning)
            return;

        _isBossReturning = true;
        if (_bossAbilitySystem.Raise(new BossDefeatedEvent()) == 0)
        {
            EndGame(GameOutcome.Victory);
            return;
        }
        Enqueue(new ActionStep(() =>
        {
            _isBossReturning = false;
            if (Boss.IsDefeated)
                EndGame(GameOutcome.Victory);
        }));
    }

    // From its enrage round on, the attacks of the boss rise every round.
    internal void EnrageBoss()
    {
        BossData data = Boss.Data;
        if (data == null || data.enrageRound <= 0 || Round < data.enrageRound || data.enrageAttack <= 0)
            return;

        if (Round == data.enrageRound)
            Enqueue(new MessagePopupStep(Texts.Get("Wut"), Texts.Format($"{Boss.BossName} wird wütend! Ab jetzt steigen alle Angriffe jede Runde um {data.enrageAttack}.")) { Symbol = BossSymbol.Time });
        Boss.AddAttackBonus(data.enrageAttack);
    }

    internal IGameStep CreateAttackStep(PlannedBossAttack attack) => new MessagePopupStep(attack.Name, attack.Describe,
        () => Heroes.ReceiveAttack(attack, () => _bossAbilitySystem.Raise(new HeroHurtEvent { Hero = attack.Target })))
    {
        IsOptional = () => attack.Damage <= 0,
        Symbol = BossSymbol.Attack
    };

    // For the preview of the boss editor: shows an ability as if its moment had come.
    public void TryAbility(BossTrigger trigger) => HandleBossTriggerDue(trigger, new PhaseEnteredEvent(CurrentPhase));

    private void HandleBossTriggerDue(BossTrigger trigger, BattleEvent battleEvent)
    {
        if (trigger.silent)
        {
            Enqueue(new ActionStep(() => _bossAbilitySystem.Prepare(trigger, battleEvent).Apply()));
            return;
        }

        Log($"Boss trigger: {trigger.triggerName}");
        PreparedBossTrigger prepared = null;
        _stepQueue.Enqueue(new MessagePopupStep(
            trigger.triggerName,
            () =>
            {
                prepared = _bossAbilitySystem.Prepare(trigger, battleEvent);
                return prepared.Message;
            },
            () =>
            {
                Log(prepared.Summary);
                ApplyAbility(trigger, prepared);
            }) { Symbol = trigger.Symbol });
        UpdateScanWindow();
    }

    private void HandleBossTriggerPrevented(BossTrigger trigger)
    {
        Log($"Boss trigger prevented: {trigger.triggerName}");
        Enqueue(new MessagePopupStep(Texts.Get("Verhindert!"), Texts.Get("Der Boss wollte eine Zeit-Fähigkeit einsetzen. Eure Karte hat sie verhindert.")) { Symbol = BossSymbol.Time });
    }

    // Heroes with a matching card may first prevent the ability for themselves.
    private void ApplyAbility(BossTrigger trigger, PreparedBossTrigger prepared)
    {
        Player[] holders = trigger.IsRecurring
            ? prepared.Targets.Where(player => player.HasWard(Ward.RecurringAbility)).ToArray()
            : Array.Empty<Player>();
        if (holders.Length == 0)
        {
            prepared.Apply();
            return;
        }

        foreach (Player holder in holders)
            _stepQueue.EnqueueNext(new ChoiceStep(trigger.triggerName,
                () => Texts.Format($"{holder.DisplayName}: Möchtest du den Fluch des Raben ablegen, damit dich diese Fähigkeit nicht trifft?"),
                new[]
                {
                    new ChoiceOption(Texts.Get("Ja"), () =>
                    {
                        holder.RemoveWard(Ward.RecurringAbility);
                        Table?.DiscardUsedWards();
                        prepared.Protect(holder);
                    }),
                    new ChoiceOption(Texts.Get("Nein"))
                }) { Symbol = trigger.Symbol, Hero = holder, Question = new Question(QuestionKind.PreventAbility, hero: holder) });
        _stepQueue.EnqueueNext(new ActionStep(prepared.Apply));
    }

    private void AskToPreventDamage(Player victim, int amount, Action lose)
    {
        Player FindHolder() => _players.FirstOrDefault(player => player.HasWard(Ward.HealthLoss));
        _stepQueue.EnqueueNext(new ChoiceStep(Texts.Get("Träne des Mitleids"),
            () => Texts.Format($"{victim.DisplayName} verliert {amount} Leben. Möchte {FindHolder().DisplayName} die Träne des Mitleids ablegen, um das zu verhindern?"),
            new[]
            {
                new ChoiceOption(Texts.Get("Ja"), () =>
                {
                    FindHolder().RemoveWard(Ward.HealthLoss);
                    Table?.DiscardUsedWards();
                }),
                new ChoiceOption(Texts.Get("Nein"), lose)
            },
            () => FindHolder() != null, lose) { Hero = FindHolder(), Question = new Question(QuestionKind.PreventLoss, amount, victim) });
    }

    // Ability of the mage.
    private void HandleHealthLost(Player player, int amount)
    {
        if (!player.Has(ClassType.Mage))
            return;
        _stepQueue.EnqueueNext(!UsesVirtualCards(player)
            ? new MessagePopupStep(player.DisplayName, Texts.Get("Du hast Leben verloren und darfst 1 Karte ziehen."))
            : new MessagePopupStep(player.DisplayName, Texts.Get("Du hast Leben verloren und ziehst 1 Karte."), () => Table.Draw(player, 1)) { IsOptional = () => true });
    }

    // Ability of the halfling. Only cards of the current player break shields.
    private void HandleShieldBroken(ShieldType type)
    {
        if (CurrentPhase == GamePhase.Action && CurrentPlayer != null && CurrentPlayer.Has(HeroType.Halfing))
            _stepQueue.EnqueueNext(new MessagePopupStep(CurrentPlayer.DisplayName,
                Texts.Format($"Du hast einen Schild zerstört. Der Boss verliert {HeroAbilities.HalflingShieldDamage} Leben."),
                () => Boss.LoseHP(HeroAbilities.HalflingShieldDamage)) { IsOptional = () => true, CanContinueWithCard = true });
    }

    // The curses received since the last Action phase are turned over one by one.
    internal void RevealCurses()
    {
        foreach ((Player player, CurseCardData curse) in Heroes.DrawCurses())
            Enqueue(new MessagePopupStep($"{curse.Title}: {player.DisplayName}", curse.Text,
                () => Heroes.RevealCurse(player, curse)));
    }

    internal void RemindOfPanic() => Enqueue(new ActionStep(() =>
    {
        if (!Heroes.IsAutomatic)
            return;

        foreach (IGrouping<bool, Player> group in _players.Where(player => player.GetTokens(StatusEffectType.Panic) > 0).GroupBy(UsesVirtualCards))
        {
            string names = string.Join(", ", group.Select(player => player.DisplayName));
            _stepQueue.EnqueueNext(new MessagePopupStep(Texts.Get("Panik"), group.Key
                ? Texts.Format($"{names}: Solange ihr Panik habt, entscheidet der Zufall, welche Handkarte ihr spielt. Jede gespielte Handkarte entfernt 1 Panikmarker.")
                : Texts.Format($"{names}: Mischt eure Handkarten und spielt eine zufällige, solange ihr Panik habt. Jede gespielte Handkarte entfernt 1 Panikmarker.")));
        }
    }));

    // Panic and curses react to every card from the hand once it is resolved.
    private void HandleHandCardPlayed(Player player, CardData card, bool wasPanicking)
    {
        if (wasPanicking)
            Heroes.RemoveToken(player, StatusEffectType.Panic);

        if (!Heroes.IsAutomatic)
            return;

        foreach (CurseCardData curse in player.Curses.Where(curse => curse.rule == CurseRule.ForEachHandCard && card.Contains(curse.handCards)).ToArray())
        {
            string consequence = curse.token == StatusEffectType.None
                ? Texts.Format($"verliert {curse.amount} Leben")
                : Texts.Format($"erhält {GameText.GetTokens(curse.amount, curse.token)}");
            Enqueue(new MessagePopupStep(Texts.Get("Fluch"), $"{player.DisplayName} {consequence}.", () => Heroes.Suffer(player, curse)));
        }
    }

    public void Start()
    {
        Table?.Begin(this);
        _phaseStateMachine.Start(this);
    }

    // Call regularly (every frame); advances to the next phase once nothing is pending.
    // Returns whether that has changed anything.
    public bool Tick()
    {
        if (IsGameOver || Dialogs.HasActiveMessagePopup || _stepQueue.IsBusy)
            return false;

        if (_isPhasePopupSkipped)
        {
            _isPhasePopupSkipped = false;
            ExecuteCurrentPhase();
            return true;
        }

        return _phaseStateMachine.Tick(this);
    }

    // Without the popup, the phase starts with the next tick, when everyone knows of it.
    public void ShowPhasePopup(GamePhase phase, string instructionText, bool isNecessary = true)
    {
        if (OnlyNecessaryMessages && !isNecessary)
            SkipPhasePopup();
        else
            Dialogs.RequestPhasePopup(phase, instructionText);
    }

    internal void SkipPhasePopup() => _isPhasePopupSkipped = true;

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
            ? Texts.Format($"{Boss.BossName} ist in Runde {Round} besiegt. Ihr habt gewonnen!")
            : Texts.Format($"{Boss.BossName} hat euch in Runde {Round} besiegt.");
        Log(message);
        Dialogs.RequestMessage(outcome == GameOutcome.Victory ? Texts.Get("Sieg!") : Texts.Get("Niederlage"), message);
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

    // Why a card was refused. The players answer by showing another one.
    private void ShowRefusal(string title, string message) =>
        Enqueue(new MessagePopupStep(title, message) { CanContinueWithCard = true });

    // Called by the HUD when an answer of a question is tapped.
    public void ChooseOption(int index)
    {
        if (!Dialogs.IsChoosing || !(_stepQueue.CurrentStep is ChoiceStep choice))
            return;

        Dialogs.DismissMessage();
        choice.Choose(index);
        _stepQueue.CompleteCurrentStep();
        CheckAutoAdvancePhase();
        UpdateScanWindow();
    }

    // Called by the HUD when a hero has chosen cards, by their positions in the selection.
    public bool ChooseCards(IReadOnlyList<int> chosen)
    {
        if (!(_stepQueue.CurrentStep is CardSelectionStep selection) || !Dialogs.ActiveCardSelection.Accepts(chosen))
            return false;

        Dialogs.EndCardSelection();
        selection.TryChoose(chosen);
        _stepQueue.CompleteCurrentStep();
        CheckAutoAdvancePhase();
        UpdateScanWindow();
        return true;
    }

    public void DismissMessagePopup()
    {
        // A question needs an answer.
        if (Dialogs.IsChoosing)
            return;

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
        if (!IsGameOver && !_isPhasePopupSkipped && !_stepQueue.IsBusy && !Dialogs.HasActivePhasePopup && !Dialogs.HasActiveMessagePopup)
            _phaseStateMachine.CurrentPhase.OnIdle();
    }

    // ICardInteraction implementation
    int ICardInteraction.CurrentRound => Round;

    void ICardInteraction.ShowMessage(string title, string message, CardMessage kind, Action onDismissed) =>
        Enqueue(new MessagePopupStep(title, message, onDismissed)
        {
            IsOptional = () => kind != CardMessage.Report,
            CanContinueWithCard = kind != CardMessage.Prompt
        });

    void ICardInteraction.ShowChoice(string title, string message, IReadOnlyList<ChoiceOption> options, Question about) =>
        Enqueue(new ChoiceStep(title, () => message, options) { Hero = CurrentPlayer, Question = about });

    void ICardInteraction.SelectPlayer(string prompt, Question about, Action<Player> onSelected, Func<Player, bool> canSelect) =>
        Enqueue(new PlayerSelectionStep(onSelected, canSelect, prompt) { Hero = CurrentPlayer, Question = about });

    void ICardInteraction.SelectShield(string prompt, Action<ShieldType> onSelected) =>
        Enqueue(new ShieldSelectionStep(onSelected, prompt) { Hero = CurrentPlayer });

    void ICardInteraction.GrantExtraActions(Player player, int count)
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.GrantExtraActions(player, count);
    }

    void ICardInteraction.BeginExtraTurn(Player target, Action onFinished, CardPlay play)
    {
        if (_phaseStateMachine.CurrentPhase is ActionPhase actionPhase)
            actionPhase.BeginExtraTurn(this, target, onFinished, play);
        UpdateScanWindow();
    }

    bool ICardInteraction.TryClaimFirstWound() =>
        _phaseStateMachine.CurrentPhase is ActionPhase actionPhase && actionPhase.TryClaimFirstWound();

    void ICardInteraction.PreventNextRecurringAbility() => _bossAbilitySystem.PreventNextRecurring();

    // IBossInteraction implementation
    void IBossInteraction.Tell(BossSymbol symbol, string title, string message, Action onDismissed) =>
        _stepQueue.EnqueueNext(new MessagePopupStep(title, message, onDismissed) { Symbol = symbol });

    void IBossInteraction.Ask(BossSymbol symbol, string title, string question, IReadOnlyList<ChoiceOption> options, Question about) =>
        _stepQueue.EnqueueNext(new ChoiceStep(title, () => question, options) { Symbol = symbol, Question = about });

    void IBossInteraction.ChooseHero(BossSymbol symbol, string title, string prompt, Action<Player> onChosen)
    {
        _stepQueue.EnqueueNext(new MessagePopupStep(title, prompt) { Symbol = symbol });
        _stepQueue.EnqueueNext(new PlayerSelectionStep(onChosen, null));
    }

    void IBossInteraction.ExecutePlannedAttacks(bool planNewAttacks)
    {
        foreach (PlannedBossAttack attack in Boss.TakePlannedAttacks())
            _stepQueue.EnqueueNext(CreateAttackStep(attack));
        if (planNewAttacks)
            _stepQueue.EnqueueNext(new ActionStep(Boss.PlanAttacks));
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

        if (_phaseStateMachine.CurrentPhase.IsComplete)
        {
            Log($"Card '{qrId}' ignored: all actions are used.");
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

        if (UsesVirtualCards(CurrentPlayer))
        {
            Log($"Card '{qrId}' ignored: {CurrentPlayer.DisplayName} plays with virtual cards.");
            return false;
        }

        if (!_cardRegistry.TryGetCard(qrId, out CardData card))
        {
            Log($"No card registered for QR ID '{qrId}'.");
            if (_missingCards.TryGetCard(qrId, out CardData missing))
                ShowRefusal(Texts.Get("Karte nicht aktiviert"), Texts.Format($"„{missing.Title}“ ist in eurer Kartenbibliothek nicht aktiviert."));
            else if (_lockedItems.TryGetCard(qrId, out CardData locked))
                ShowRefusal(Texts.Get("Gegenstand nicht dabei"), Texts.Format($"„{locked.Title}“ habt ihr in diesem Kampf nicht dabei."));
            else
                ShowRefusal(Texts.Get("Unbekannte Karte"), Texts.Format($"Zu diesem QR-Code gibt es keine Karte: {qrId}"));
            return false;
        }

        if (!CanCurrentPlayerUseCard(card))
        {
            string message = Texts.Format($"Die Karte ist nur für {GameText.GetName(card.heroType, card.classType)}, nicht für {CurrentPlayer.DisplayName}.");
            Log($"Card '{card.cardName}' cannot be played: {message}");
            ShowRefusal(Texts.Get("Karte passt nicht"), message);
            return false;
        }

        UpdateScanWindow();
        PlayCard(card);
        return true;
    }

    // The current player gives up one action.
    internal void SkipAction()
    {
        TakeNextPlay();
        Enqueue(new ActionStep(PerformPlayerAction));
    }

    private CardPlay TakeNextPlay() => _phaseStateMachine.CurrentPhase is ActionPhase actionPhase ? actionPhase.TakeNextPlay() : default;

    // The card has already been checked. Other steps may be running.
    internal void PlayCard(CardData card)
    {
        // The action is consumed only after all card popups, hit reactions, and shield breaks
        // in the queue are acknowledged.
        Player player = CurrentPlayer;
        CardPlay play = TakeNextPlay();
        bool isHandCard = !card.isItem && !play.IsFromPile;
        bool isPanicking = player.GetTokens(StatusEffectType.Panic) > 0;
        _cardEffectResolver.Resolve(player, card, play, () =>
        {
            if (isHandCard)
                HandleHandCardPlayed(player, card, isPanicking);
            _bossAbilitySystem.Raise(new CardPlayedEvent(card) { Hero = player });
            _stepQueue.Enqueue(new ActionStep(PerformPlayerAction));
        });
        UpdateScanWindow();
    }

    private void UpdateScanWindow()
    {
        OnScanWindowUpdated?.Invoke(IsWaitingForCard);
    }

    // True if a card shown now is played, or at least confirms the open message.
    public bool IsWaitingForCard => CanScanCard || CanContinueWithCard;

    private bool CanContinueWithCard => !IsGameOver
        && Dialogs.HasActiveMessagePopup
        && Dialogs.CanContinueWithCard
        && CurrentPhase == GamePhase.Action
        && CurrentPlayer != null;

    // The players show the next card instead of confirming what they have read. Returns whether
    // the card can be played now; an important message or a choice still has to be answered first.
    public bool ContinueToNextCard()
    {
        while (CanContinueWithCard)
            DismissMessagePopup();
        return CanScanCard;
    }

    public bool CanScanCard => !IsGameOver
        && !_stepQueue.IsBusy
        && !Dialogs.HasActivePhasePopup
        && !Dialogs.HasActiveMessagePopup
        && CurrentPhase == GamePhase.Action
        // The last action is used, and the next phase starts with the next tick.
        && !_phaseStateMachine.CurrentPhase.IsComplete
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
