using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Scene adapter and composition root: builds a GameSession from the Inspector data, connects
// it to the QR reader, and drives it from Unity's lifecycle. All rules live in GameSession.
public class GameManager : MonoBehaviour
{
    [SerializeField] private int actionsPerPlayer = 3;
    [SerializeField] private List<Player> players = new List<Player>
    {
        new Player(1),
        new Player(2),
        new Player(3),
        new Player(4)
    };
    [SerializeField] private BossData bossData;
    [SerializeField] private CardDatabase cardDatabase;
    [SerializeField] private ReferenceCardDatabase referenceCards;
    [SerializeField] private QRCodeReader qrCodeReader;
    [SerializeField] private PhaseInstructions phaseInstructions = new PhaseInstructions();

    private readonly ScannedCodeFilter _scannedCodes = new ScannedCodeFilter();
    private GameSession _session;
    private IFightControl _control;
    private Action _stopListening;

    public GameSettings Settings { get; } = new GameSettings();

    // Null if the heroes need no camera, because the scene has none or their cards are virtual.
    public QRCodeReader QrCodeReader => NeedsCamera ? qrCodeReader : null;

    // What the last victory brought the group, or null.
    public VictoryLoot Loot { get; private set; }

    private static OnlineLobby Lobby => FightRequest.Current?.Lobby;
    private static bool UsesVirtualCards => FightRequest.Current?.Decks != null;

    // Online only the players of this device count.
    private static bool NeedsCamera => Lobby == null
        ? !UsesVirtualCards
        : FightRequest.Current.OnlineFight.Members.Any(member => member.usesPrintedCards && Lobby.IsMine(member.seat));

    // Created on first access, so views may subscribe in their own Awake/OnEnable regardless of
    // script execution order. The fight itself begins in Start.
    public GameSession Session => _session ??= CreateSession();

    // What the views use for everything the players do. An online fight catches up with the others
    // before anybody sees it.
    public IFightControl Control => _control ??= Lobby == null
        ? new LocalFightControl(Session)
        : new OnlineFight(Lobby, FightRequest.Current.OnlineFight, Session);

    private VirtualTable CreateTable(FightRequest request, IReadOnlyList<CardData> cards, IReadOnlyList<CardData> items, IRandom random)
    {
        CardData test = request.TestCard;
        if (test != null && test.isItem)
            items = (items ?? VirtualTable.GetItemsOfRank(cards, request.Rank)).Append(test).ToList();
        var table = new VirtualTable(players, request.Decks, cards, request.Rank, random, items);
        if (test != null && !test.isItem)
            table.PutInHand(table.Seats[0].Player, test);
        return table;
    }

    private GameSession CreateSession()
    {
        GameLanguage.Apply();
        // The menu decides who fights whom. Without it, the Inspector data is used.
        FightRequest request = FightRequest.Current;
        if (request?.Lobby != null)
            return CreateOnlineSession(request);

        if (request != null)
        {
            bossData = request.Boss;
            players = request.Party.CreatePlayers(request.Rank, request.HeroCards);
        }

        if (bossData == null)
            Debug.LogWarning("[GameManager] No BossData assigned; boss will remain uninitialized.");
        if (cardDatabase == null)
            Debug.LogWarning("[GameManager] No CardDatabase assigned; no cards are available.");

        foreach (Player player in players.Where(player => !player.HasKnownCards))
            player.SetMaxHealth(Settings.GetStartHealth(player.PlayerNumber));

        IReadOnlyList<CardData> cards = request?.Run != null ? request.Run.AllCards : cardDatabase != null ? cardDatabase.Cards : new List<CardData>();
        IReadOnlyList<CardData> items = request?.Run?.Items ?? request?.Items;
        // If somebody has chosen them, the others stay in the box.
        bool isChoice = request?.Items != null || request?.Run?.Plan.choosesItems == true;
        if (items != null)
            cards = cards.Union(items).ToList();
        // Virtual cards need no printed ones, so it does not matter which the players own.
        CardCollection collection = UsesVirtualCards ? null : new CardCollection();
        IReadOnlyList<CardData> playable = collection?.GetPlayable(cards) ?? cards;
        List<CardData> locked = playable.Where(card => isChoice && card != null && card.isItem).Except(items ?? new List<CardData>()).ToList();
        var random = new SystemRandom();
        var session = new GameSession(new GameSetup
        {
            Boss = bossData,
            Difficulty = request?.Difficulty ?? Difficulty.Advanced,
            Players = players,
            Cards = playable.Except(locked).ToList(),
            LockedItems = locked,
            MissingCards = collection?.GetMissing(cards) ?? new List<CardData>(),
            Curses = referenceCards != null ? referenceCards.Curses : new List<CurseCardData>(),
            ActionsPerPlayer = actionsPerPlayer,
            TrackHeroes = TracksHeroes,
            CardTable = UsesVirtualCards ? CreateTable(request, cards, items, random) : null,
            Random = random,
            OnlyNecessaryMessages = Settings.OnlyNecessaryMessages,
            PhaseInstructions = phaseInstructions
        });
        session.OnActionLog += message => Debug.Log($"[GameManager] {message}");
        session.OnGameEnded += outcome =>
        {
            if (request != null && outcome == GameOutcome.Victory)
                RecordVictory(request, cards);
        };
        return session;
    }

    // The lobby records the victory, see LobbyState.
    private GameSession CreateOnlineSession(FightRequest request)
    {
        GameSession session = OnlineFightSetup.Create(request.OnlineFight, request.Boss, cardDatabase.Cards, referenceCards.Curses,
            request.HeroCards, phaseInstructions, actionsPerPlayer);
        players = session.Players.ToList();
        session.OnGameEnded += outcome =>
        {
            if (outcome == GameOutcome.Victory)
                Loot = OnlineLoot.Create(cardDatabase.Cards, request.Lobby, request.OnlineFight);
        };
        return session;
    }

    // Virtual cards depend on tokens and health, so the app has to know them.
    private bool TracksHeroes => Settings.TrackHeroes || UsesVirtualCards;

    private void RecordVictory(FightRequest request, IReadOnlyList<CardData> cards)
    {
        request.IsWon = true;
        // A random monster is gone after the next one, so nobody has to remember the victory.
        if (request.IsTrial || QuickMonster.Is(request.Boss))
            return;

        if (request.Run != null)
        {
            Loot = request.Run.RecordVictory(request.Stage, request.Difficulty, UsesVirtualCards);
            return;
        }

        var groups = new GroupStore();
        HeroGroup group = groups.Find(request.GroupId);
        if (group == null)
            return;

        // Everybody can make a weak boss with a high rank, so it brings neither rank nor loot.
        if (CustomBoss.IsCustom(request.Boss))
        {
            group.RecordVictory(request.Boss.name, 0, request.Difficulty);
            groups.Save();
            return;
        }

        int oldRank = group.rank;
        group.RecordVictory(request.Boss, request.Difficulty);
        groups.Save();
        Loot = new VictoryLoot(cards, oldRank, group.rank, UsesVirtualCards ? group.members : null, _ => groups.Save());
    }

    // Settings apply immediately, also in the middle of a fight.
    private void ApplySettings()
    {
        if (Lobby != null)
            return;

        Session.Heroes.SetAutomatic(TracksHeroes);
        Session.OnlyNecessaryMessages = Settings.OnlyNecessaryMessages;
        foreach (Player player in players.Where(player => !player.HasKnownCards))
        {
            int startHealth = Settings.GetStartHealth(player.PlayerNumber);
            if (player.MaxHealth != startHealth)
                player.SetMaxHealth(startHealth);
        }
    }

    private void Awake()
    {
        Settings.OnChanged += ApplySettings;

        if (qrCodeReader == null)
        {
            Debug.LogWarning("[GameManager] No QRCodeReader assigned; cards can only be played through test controls.");
            return;
        }

        if (!NeedsCamera)
        {
            // Before its Start, so nobody is asked for the camera.
            qrCodeReader.enabled = false;
            return;
        }

        // An online fight starts as soon as somebody asks for it.
        _ = Control;
        qrCodeReader.OnQRCodeScanned += HandleQRCodeScanned;
        qrCodeReader.OnCodeSeenWhilePaused += HandleCodeSeenWhilePaused;
        Session.OnScanWindowUpdated += HandleScanWindowUpdated;
    }

    private void OnDestroy()
    {
        Settings.OnChanged -= ApplySettings;
        _stopListening?.Invoke();

        if (qrCodeReader == null)
            return;

        qrCodeReader.OnQRCodeScanned -= HandleQRCodeScanned;
        qrCodeReader.OnCodeSeenWhilePaused -= HandleCodeSeenWhilePaused;
        Session.OnScanWindowUpdated -= HandleScanWindowUpdated;
    }

    private void Start()
    {
        if (Control is OnlineFight fight)
        {
            OnlineLobby lobby = Lobby;
            lobby.OnChanged += fight.CatchUp;
            _stopListening = () => lobby.OnChanged -= fight.CatchUp;
            fight.CatchUp();
        }
        else
            Session.Start();
    }

    // Online the moves of all players drive the fight.
    private void Update()
    {
        if (!Control.IsOnline)
            Session.Tick();
    }

    // Only the players of the hero whose turn it is show their card.
    private bool IsWaitingForScan => Session.IsWaitingForCard && Control.Controls(Session.CurrentPlayer) && !Session.UsesVirtualCards(Session.CurrentPlayer);

    private void HandleScanWindowUpdated(bool isWaiting) => qrCodeReader.SetScanningEnabled(isWaiting && IsWaitingForScan);

    private void HandleCodeSeenWhilePaused(string qrId) => _scannedCodes.KeepIfStillThere(qrId, Time.realtimeSinceStartup);

    // Without popups the next action starts while the played card is still in front of the camera.
    private void HandleQRCodeScanned(string qrId)
    {
        if (_scannedCodes.IsNew(qrId, Time.realtimeSinceStartup))
        {
            if (Control.IsOnline ? IsWaitingForScan && Control.Submit(FightMove.Play(FightAction.ScanCard, qrId)) : Session.ContinueToNextCard())
            {
                ScanSound.Play();
                if (!Control.IsOnline)
                    Session.UseCardByQrId(qrId);
            }
            else
                _scannedCodes.Forget();
        }

        // The reader stops after every code.
        qrCodeReader.SetScanningEnabled(IsWaitingForScan);
    }
}
