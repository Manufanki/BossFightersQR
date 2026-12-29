using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The menu before a fight: table, overview, bosses of a campaign, boss information. Exactly
// one screen is visible. Views are rebuilt whenever PanelRenderer reloads its UI tree.
[RequireComponent(typeof(PanelRenderer))]
public class MenuHUD : MonoBehaviour
{
    [SerializeField] private CampaignLibrary library;
    [SerializeField] private CardDatabase cardDatabase;
    [SerializeField] private HeroCardDatabase heroCardDatabase;
    [SerializeField] private QRCodeReader qrCodeReader;
    [Tooltip("Reference width and height for screens that are taller than wide, e.g. phones.")]
    [SerializeField] private Vector2Int portraitResolution = new Vector2Int(540, 960);
    [Tooltip("Reference width and height for phones held sideways.")]
    [SerializeField] private Vector2Int phoneLandscapeResolution = new Vector2Int(960, 440);

    private readonly List<UiView> _views = new List<UiView>();
    private readonly CampaignProgress _progress = new CampaignProgress();
    private PanelRenderer _panelRenderer;
    private ResponsivePanel _panel;
    private VisualElement _root;
    private int _uiVersion = -1;

    private TableScreen _table;
    private OverviewScreen _overview;
    private BossListScreen _bossList;
    private BossInfoScreen _bossInfo;

    // Shows the current screen again after a UI reload.
    private Action _showCurrent;

    public Party Party { get; private set; }

    private void Awake()
    {
        _panelRenderer = GetComponent<PanelRenderer>();
        _panel = new ResponsivePanel(_panelRenderer, portraitResolution, phoneLandscapeResolution);

        // After a fight the group is still at the table and continues its campaign.
        FightRequest lastFight = FightRequest.Current;
        Party = lastFight?.Party ?? new Party();
        if (lastFight != null)
            _showCurrent = () => ShowBossList(lastFight.Campaign);
        else
            _showCurrent = ShowTable;

        _panelRenderer.RegisterUIReloadCallback(HandleUIReload);
    }

    private void OnDestroy() => _panelRenderer.UnregisterUIReloadCallback(HandleUIReload);

    private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        if (_uiVersion == version)
            return;

        _uiVersion = version;
        _root = root;
        _panel.SetRoot(root);
        if (isActiveAndEnabled)
            BuildViews();
    }

    private void Update() => _panel.Update();

    private void OnEnable() => BuildViews();

    private void OnDisable() => ReleaseViews();

    private void BuildViews()
    {
        ReleaseViews();
        if (_root == null)
            return;

        var settings = new SettingsView(_root, new GameSettings(), () => Party.CreatePlayers());
        var popup = new MenuPopup(_root);
        IEnumerable<CardData> cards = cardDatabase != null ? cardDatabase.Cards : new List<CardData>();
        IEnumerable<HeroCardData> heroCards = heroCardDatabase != null ? heroCardDatabase.Cards : new List<HeroCardData>();
        _table = new TableScreen(_root, Party, new PartyStore(), new HeroCardRegistry(heroCards), new HeroCardStore(), new CardRegistry(cards), qrCodeReader,
            popup, ShowOverview);
        _overview = new OverviewScreen(_root, library, _progress, ShowTable, ShowBossList);
        _bossList = new BossListScreen(_root, library, _progress, ShowOverview, ShowBossInfo, settings.Open);
        _bossInfo = new BossInfoScreen(_root, _progress, ShowBossList, StartFight);
        _views.AddRange(new UiView[] { settings, popup, new CameraView(_root, qrCodeReader), _table, _overview, _bossList, _bossInfo });
        _showCurrent();
    }

    private void ReleaseViews()
    {
        foreach (UiView view in _views)
            view.Dispose();
        _views.Clear();
    }

    private void ShowTable()
    {
        _showCurrent = ShowTable;
        ShowOnly(_table);
    }

    private void ShowOverview()
    {
        _showCurrent = ShowOverview;
        _overview.Refresh();
        ShowOnly(_overview);
    }

    private void ShowBossList(CampaignData campaign)
    {
        _showCurrent = () => ShowBossList(campaign);
        _bossList.Refresh(campaign);
        ShowOnly(_bossList);
    }

    private void ShowBossInfo(CampaignData campaign, BossData boss)
    {
        _showCurrent = () => ShowBossInfo(campaign, boss);
        _bossInfo.Refresh(campaign, boss);
        ShowOnly(_bossInfo);
    }

    private void ShowOnly(MenuScreen visible)
    {
        foreach (MenuScreen screen in new MenuScreen[] { _table, _overview, _bossList, _bossInfo })
            screen.SetActive(screen == visible);
    }

    private void StartFight(CampaignData campaign, BossData boss, Difficulty difficulty) =>
        GameScenes.OpenFight(new FightRequest { Party = Party, Campaign = campaign, Boss = boss, Difficulty = difficulty });
}
