using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The menu before a fight: overview, groups, table, bosses of a campaign, boss information.
// Exactly one screen is visible; only a fight needs a group with heroes at the table. Views are
// rebuilt whenever PanelRenderer reloads its UI tree.
[RequireComponent(typeof(PanelRenderer))]
public class MenuHUD : MonoBehaviour
{
    [SerializeField] private CampaignLibrary library;
    [SerializeField] private CardDatabase cardDatabase;
    [SerializeField] private HeroCardDatabase heroCardDatabase;
    [SerializeField] private ReferenceCardDatabase referenceCards;
    [SerializeField] private QRCodeReader qrCodeReader;
    [Tooltip("Reference width and height for screens that are taller than wide, e.g. phones.")]
    [SerializeField] private Vector2Int portraitResolution = new Vector2Int(540, 960);
    [Tooltip("Reference width and height for phones held sideways.")]
    [SerializeField] private Vector2Int phoneLandscapeResolution = new Vector2Int(960, 440);

    private readonly List<UiView> _views = new List<UiView>();
    private readonly GameSettings _settings = new GameSettings();
    private GroupStore _groups;
    private HeroCardRegistry _heroCards;
    private SimulationCards _simulationCards;
    private PanelRenderer _panelRenderer;
    private ResponsivePanel _panel;
    private VisualElement _root;
    private int _uiVersion = -1;

    private OverviewScreen _overview;
    private GroupListScreen _groupList;
    private GroupScreen _group;
    private TableScreen _table;
    private BossListScreen _bossList;
    private BossInfoScreen _bossInfo;
    private DeckScreen _decks;
    private MenuPopup _popup;

    // Shows the current screen again after a UI reload.
    private Action _showCurrent;

    // Where the players wanted to go when they were asked for their group.
    private Action _afterGroup;
    private Action _afterTable;

    // Shown once, after a fight that raised the rank.
    private string _rankNews;

    // The table of the active group.
    public Party Party { get; } = new Party();

    private void Awake()
    {
        _panelRenderer = GetComponent<PanelRenderer>();
        _panel = new ResponsivePanel(_panelRenderer, portraitResolution, phoneLandscapeResolution);

        _heroCards = new HeroCardRegistry(heroCardDatabase != null ? heroCardDatabase.Cards : new List<HeroCardData>());
        _groups = new GroupStore();
        OldSaveImport.Run(_groups, library.campaigns.SelectMany(campaign => campaign.bosses).Select(entry => entry.boss).Distinct());
        SeatActiveGroup();
        Party.OnChanged += SaveParty;

        // After a fight the group continues its campaign.
        _afterGroup = ShowOverview;
        FightRequest lastFight = FightRequest.Current;
        if (lastFight?.Campaign != null)
            _showCurrent = () => ShowBossList(lastFight.Campaign);
        else
            _showCurrent = ShowOverview;
        if (lastFight != null)
            _rankNews = DescribeNewRank(lastFight);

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

        var settings = new SettingsView(_root, _settings, CreatePlayers);
        _popup = new MenuPopup(_root);
        IReadOnlyList<CardData> cards = cardDatabase != null ? cardDatabase.Cards : new List<CardData>();
        _overview = new OverviewScreen(_root, library, _groups, () => ShowGroups(ShowOverview), ShowBossList);
        _groupList = new GroupListScreen(_root, _groups, () => _afterGroup(), ChooseGroup, EditGroup);
        _group = new GroupScreen(_root, _groups, _heroCards, CreatePlayers, _popup, LeaveGroup, () => ShowTable(ShowGroup), () => _afterGroup());
        _table = new TableScreen(_root, Party, () => Rank, _heroCards, new HeroCardStore(), new CardRegistry(cards), qrCodeReader,
            _popup, () => _afterTable());
        _bossList = new BossListScreen(_root, _groups, ShowOverview, ShowBossInfo, settings.Open);
        bool canAnalyze = cardDatabase != null && heroCardDatabase != null && referenceCards != null;
        BossAnalysisView analysis = canAnalyze ? new BossAnalysisView(_root, GetSimulationCards, () => Party.Members, () => _groups.Active?.rank) : null;
        _bossInfo = new BossInfoScreen(_root, _groups, analysis, ShowBossList, StartFight);
        _decks = new DeckScreen(_root, cards, SaveParty, settings.Open);
        if (analysis != null)
            _views.Add(analysis);
        _views.AddRange(new UiView[] { settings, _popup, new CameraView(_root, qrCodeReader, _settings), _overview, _groupList, _group, _table, _bossList, _bossInfo, _decks });
        _showCurrent();

        if (_rankNews != null)
            _popup.ShowMessage("Neuer Rang", _rankNews);
        _rankNews = null;
    }

    private void ReleaseViews()
    {
        foreach (UiView view in _views)
            view.Dispose();
        _views.Clear();
    }

    // Only needed once somebody wants to know their chances.
    private SimulationCards GetSimulationCards() => _simulationCards ??= new SimulationCards(cardDatabase.Cards, heroCardDatabase.Cards,
        referenceCards.Curses, ScriptableObject.CreateInstance<CardData>());

    private int Rank => _groups.Active?.rank ?? 0;

    private IReadOnlyList<Player> CreatePlayers() => Party.CreatePlayers(Rank, _heroCards);

    private void SeatActiveGroup() => Party.Load(_groups.Active?.members.ToArray() ?? new PartyMember[0]);

    // A hero who was picked up keeps their old seat until they sit down again or are discarded.
    private void SaveParty()
    {
        if (_groups.Active == null || !Party.Draft.IsEmpty)
            return;

        _groups.Active.members = Party.Members.ToList();
        _groups.Save();
    }

    private void ChooseGroup(HeroGroup group)
    {
        _groups.Activate(group);
        SeatActiveGroup();
        _afterGroup();
    }

    // The group that is edited is the active one, because the table belongs to it.
    private void EditGroup(HeroGroup group)
    {
        _groups.Activate(group);
        SeatActiveGroup();
        ShowGroup();
    }

    // The group may have been deleted.
    private void LeaveGroup()
    {
        SeatActiveGroup();
        ShowGroups(_afterGroup);
    }

    private void ShowGroups(Action afterwards)
    {
        _afterGroup = afterwards;
        _showCurrent = () => ShowGroups(afterwards);
        _groupList.Refresh();
        ShowOnly(_groupList);
    }

    private void ShowGroup()
    {
        _showCurrent = ShowGroup;
        _group.Refresh(_groups.Active);
        ShowOnly(_group);
    }

    private void ShowTable(Action afterwards)
    {
        _afterTable = afterwards;
        _showCurrent = () => ShowTable(afterwards);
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
        foreach (MenuScreen screen in new MenuScreen[] { _overview, _groupList, _group, _table, _bossList, _bossInfo, _decks })
            screen.SetActive(screen == visible);
    }

    private void StartFight(CampaignData campaign, BossData boss, Difficulty difficulty)
    {
        if (Party.IsEmpty)
        {
            if (_groups.Active == null)
                _groups.Create();
            ShowTable(() => ShowBossInfo(campaign, boss));
            _popup.ShowMessage("Wer kämpft?", $"Nehmt zuerst Platz am Tisch. „{_groups.Active.name}“ merkt sich eure Helden für das nächste Mal.");
            return;
        }

        if (_settings.VirtualCards)
            ShowDecks(campaign, boss, difficulty);
        else
            OpenFight(campaign, boss, difficulty, null);
    }

    // The heroes may change their decks before every fight.
    private void ShowDecks(CampaignData campaign, BossData boss, Difficulty difficulty)
    {
        _showCurrent = () => ShowDecks(campaign, boss, difficulty);
        _decks.Refresh(Party.Members, Rank, () => ShowBossInfo(campaign, boss), decks => OpenFight(campaign, boss, difficulty, decks));
        ShowOnly(_decks);
    }

    private void OpenFight(CampaignData campaign, BossData boss, Difficulty difficulty, IReadOnlyList<IReadOnlyList<CardData>> decks)
    {
        GameScenes.OpenFight(new FightRequest
        {
            Party = Party,
            GroupId = _groups.Active?.id,
            Rank = Rank,
            HeroCards = _heroCards,
            Decks = decks,
            Campaign = campaign,
            Boss = boss,
            Difficulty = difficulty
        });
    }

    // Null if the fight did not raise the rank.
    private string DescribeNewRank(FightRequest fight)
    {
        HeroGroup group = _groups.Find(fight.GroupId);
        if (group == null || group.rank <= fight.Rank)
            return null;

        IEnumerable<string> newCards = Party.Members.SelectMany(member => new[]
        {
            (before: _heroCards.GetCard(member.hero, fight.Rank), now: _heroCards.GetCard(member.hero, group.rank)),
            (before: _heroCards.GetCard(member.heroClass, fight.Rank), now: _heroCards.GetCard(member.heroClass, group.rank))
        }).Where(change => change.now != change.before).Select(change => $"„{change.now.cardName}“ statt „{change.before.cardName}“").Distinct();
        string swap = string.Join("\n", newCards);
        return $"„{group.name}“ hat jetzt Rang {group.rank}." + (swap.Length > 0 ? $"\n\nTauscht eure Karten:\n{swap}" : string.Empty);
    }
}
