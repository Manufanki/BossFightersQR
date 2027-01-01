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

    public GameSettings Settings { get; } = new GameSettings();

    // Null if the heroes need no camera, because the scene has none or their cards are virtual.
    public QRCodeReader QrCodeReader => UsesVirtualCards ? null : qrCodeReader;

    // What the last victory brought the group, or null.
    public VictoryLoot Loot { get; private set; }

    private static bool UsesVirtualCards => FightRequest.Current?.Decks != null;

    // Created on first access, so views may subscribe in their own Awake/OnEnable regardless of
    // script execution order. The fight itself begins in Start.
    public GameSession Session => _session ??= CreateSession();

    private GameSession CreateSession()
    {
        // The menu decides who fights whom. Without it, the Inspector data is used.
        FightRequest request = FightRequest.Current;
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

        IReadOnlyList<CardData> cards = cardDatabase != null ? cardDatabase.Cards : new List<CardData>();
        var random = new SystemRandom();
        var session = new GameSession(new GameSetup
        {
            Boss = bossData,
            Difficulty = request?.Difficulty ?? Difficulty.Advanced,
            Players = players,
            Cards = cards,
            Curses = referenceCards != null ? referenceCards.Curses : new List<CurseCardData>(),
            ActionsPerPlayer = actionsPerPlayer,
            TrackHeroes = TracksHeroes,
            CardTable = UsesVirtualCards ? new VirtualTable(players, request.Decks, cards, request.Rank, random) : null,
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

    // Virtual cards depend on tokens and health, so the app has to know them.
    private bool TracksHeroes => Settings.TrackHeroes || UsesVirtualCards;

    private void RecordVictory(FightRequest request, IReadOnlyList<CardData> cards)
    {
        var groups = new GroupStore();
        HeroGroup group = groups.Find(request.GroupId);
        if (group == null)
            return;

        int oldRank = group.rank;
        group.RecordVictory(request.Boss, request.Difficulty);
        groups.Save();
        Loot = new VictoryLoot(cards, oldRank, group.rank, UsesVirtualCards ? group.members : null, groups.Save);
    }

    // Settings apply immediately, also in the middle of a fight.
    private void ApplySettings()
    {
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

        if (UsesVirtualCards)
        {
            // Before its Start, so nobody is asked for the camera.
            qrCodeReader.enabled = false;
            return;
        }

        qrCodeReader.OnQRCodeScanned += HandleQRCodeScanned;
        qrCodeReader.OnCodeSeenWhilePaused += HandleCodeSeenWhilePaused;
        Session.OnScanWindowUpdated += qrCodeReader.SetScanningEnabled;
    }

    private void OnDestroy()
    {
        Settings.OnChanged -= ApplySettings;

        if (qrCodeReader == null)
            return;

        qrCodeReader.OnQRCodeScanned -= HandleQRCodeScanned;
        qrCodeReader.OnCodeSeenWhilePaused -= HandleCodeSeenWhilePaused;
        Session.OnScanWindowUpdated -= qrCodeReader.SetScanningEnabled;
    }

    private void Start() => Session.Start();

    private void Update() => Session.Tick();

    private void HandleCodeSeenWhilePaused(string qrId) => _scannedCodes.KeepIfStillThere(qrId, Time.realtimeSinceStartup);

    // Without popups the next action starts while the played card is still in front of the camera.
    private void HandleQRCodeScanned(string qrId)
    {
        if (_scannedCodes.IsNew(qrId, Time.realtimeSinceStartup))
        {
            if (Session.ContinueToNextCard())
            {
                ScanSound.Play();
                Session.UseCardByQrId(qrId);
            }
            else
                _scannedCodes.Forget();
        }

        // The reader stops after every code.
        qrCodeReader.SetScanningEnabled(Session.IsWaitingForCard);
    }
}
