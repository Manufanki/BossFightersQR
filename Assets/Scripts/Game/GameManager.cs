using System.Collections.Generic;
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
    [SerializeField] private QRCodeReader qrCodeReader;
    [SerializeField] private PhaseInstructions phaseInstructions = new PhaseInstructions();

    private GameSession _session;

    // Null if the scene has no camera; cards are then entered by hand.
    public QRCodeReader QrCodeReader => qrCodeReader;

    // Created on first access, so views may subscribe in their own Awake/OnEnable regardless of
    // script execution order. The fight itself begins in Start.
    public GameSession Session => _session ??= CreateSession();

    private GameSession CreateSession()
    {
        if (bossData == null)
            Debug.LogWarning("[GameManager] No BossData assigned; boss will remain uninitialized.");
        if (cardDatabase == null)
            Debug.LogWarning("[GameManager] No CardDatabase assigned; no cards are available.");

        var session = new GameSession(new GameSetup
        {
            Boss = bossData,
            Players = players,
            Cards = cardDatabase != null ? cardDatabase.Cards : new List<CardData>(),
            ActionsPerPlayer = actionsPerPlayer,
            PhaseInstructions = phaseInstructions
        });
        session.OnActionLog += message => Debug.Log($"[GameManager] {message}");
        return session;
    }

    private void Awake()
    {
        if (qrCodeReader == null)
        {
            Debug.LogWarning("[GameManager] No QRCodeReader assigned; cards can only be played through test controls.");
            return;
        }

        qrCodeReader.OnQRCodeScanned += HandleQRCodeScanned;
        Session.OnScanWindowUpdated += qrCodeReader.SetScanningEnabled;
    }

    private void OnDestroy()
    {
        if (qrCodeReader == null)
            return;

        qrCodeReader.OnQRCodeScanned -= HandleQRCodeScanned;
        Session.OnScanWindowUpdated -= qrCodeReader.SetScanningEnabled;
    }

    private void Start() => Session.Start();

    private void Update() => Session.Tick();

    private void HandleQRCodeScanned(string qrId) => Session.UseCardByQrId(qrId);
}
