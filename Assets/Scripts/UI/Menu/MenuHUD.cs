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
    private LobbyScreen _lobby;
    private string _invitation;

    // Null unless the group plays online, see LobbyRunner.
    private OnlineLobby _heardLobby;
    private PartyMember _lobbyDeck;
    private bool _isLoadingParty;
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
        _invitation = LobbyRunner.TakeInvitation();

        // After a fight the group continues its campaign.
        _afterGroup = ShowOverview;
        FightRequest lastFight = FightRequest.Current;
        if (lastFight?.Campaign != null)
            _showCurrent = () => ShowBossList(lastFight.Campaign);
        else
            _showCurrent = ShowOverview;
        if (LobbyRunner.Current != null)
            _showCurrent = ShowLobby;
        else if (lastFight != null)
            _rankNews = DescribeNewRank(lastFight);

        _panelRenderer.RegisterUIReloadCallback(HandleUIReload);
    }

    private void OnDestroy()
    {
        _panelRenderer.UnregisterUIReloadCallback(HandleUIReload);
        ListenTo(null);
    }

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
        _overview = new OverviewScreen(_root, library, _groups, ShowGroupsOrLobby, ShowBossList);
        _groupList = new GroupListScreen(_root, _groups, () => _afterGroup(), ChooseGroup, EditGroup, JoinLobby);
        _group = new GroupScreen(_root, _groups, _heroCards, CreatePlayers, _popup, LeaveGroup, () => ShowTable(ShowGroup), OpenLobby, () => _afterGroup());
        _table = new TableScreen(_root, Party, () => Rank, _heroCards, new HeroCardStore(), new CardRegistry(cards), qrCodeReader,
            _popup, () => _afterTable());
        _bossList = new BossListScreen(_root, _groups, ShowOverview, ShowBossInfo, settings.Open);
        bool canAnalyze = cardDatabase != null && heroCardDatabase != null && referenceCards != null;
        BossAnalysisView analysis = canAnalyze ? new BossAnalysisView(_root, GetSimulationCards, () => Party.Members, () => _groups.Active?.rank) : null;
        _bossInfo = new BossInfoScreen(_root, _groups, analysis, ShowBossList, StartFight);
        _decks = new DeckScreen(_root, cards, SaveDecks, settings.Open);
        _lobby = new LobbyScreen(_root, _popup, LeaveLobby, () => ShowTable(ShowLobby), ShowLobbyDeck, ShowOverview, OpenOnlineFight);
        if (analysis != null)
            _views.Add(analysis);
        _views.AddRange(new UiView[] { settings, _popup, new CameraView(_root, qrCodeReader, _settings), _overview, _groupList, _group, _table, _bossList, _bossInfo, _decks, _lobby });
        if (_invitation.Length > 0)
            JoinLobby(_invitation);
        else if (LobbyRunner.Current != null)
            ListenTo(LobbyRunner.Current);
        else
            _showCurrent();
        _invitation = string.Empty;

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
        if (_heardLobby != null)
        {
            if (Party.Draft.IsEmpty)
                SendParty();
            return;
        }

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

    private void ListenTo(OnlineLobby lobby)
    {
        if (_heardLobby != null)
            _heardLobby.OnChanged -= HandleLobbyChanged;
        _heardLobby = lobby;
        Party.CanPickUp = lobby == null ? (Func<PartyMember, bool>)null : member => lobby.State.CanChange(member.seat, lobby.Member);
        if (lobby == null)
            return;

        lobby.OnChanged += HandleLobbyChanged;
        HandleLobbyChanged();
        if (lobby.State.Fight == null || LobbyRunner.OpenedFight == lobby.State.Fight.Id)
            _showCurrent();
    }

    // The group may have a lobby from an earlier evening.
    private void OpenLobby()
    {
        if (!CanPlayOnline())
            return;

        HeroGroup group = _groups.Active;
        _showCurrent = ShowLobby;
        ListenTo(string.IsNullOrEmpty(group.lobbyCode) ? LobbyRunner.Found(group) : LobbyRunner.Join(group.lobbyCode));
    }

    private void JoinLobby(string code)
    {
        if (!CanPlayOnline())
        {
            _showCurrent();
            return;
        }
        _showCurrent = ShowLobby;
        ListenTo(LobbyRunner.Join(code));
    }

    private bool CanPlayOnline()
    {
        if (!LobbyRunner.IsAvailable)
            _popup.ShowMessage("Online spielen", "Der Server für Online-Lobbys ist noch nicht eingerichtet.");
        return LobbyRunner.IsAvailable;
    }

    // The group stays on this device and remembers the lobby, unless it no longer exists.
    private void LeaveLobby()
    {
        HeroGroup lost = _heardLobby.Error == LobbyErrors.UnknownCode ? _groups.Groups.FirstOrDefault(group => group.lobbyCode == _heardLobby.Code) : null;
        if (lost != null)
        {
            lost.lobbyCode = string.Empty;
            _groups.Save();
        }
        ListenTo(null);
        LobbyRunner.Leave();
        SeatActiveGroup();
        ShowGroups(ShowOverview);
    }

    // Everything else in the menu works with the active group, so it becomes a copy of the online one.
    private void HandleLobbyChanged()
    {
        OnlineLobby lobby = _heardLobby;
        if (lobby.IsOpen)
        {
            _groups.Mirror(lobby.State.Group, lobby.Code);
            // A half-entered hero must not get lost, and our own changes are newer until they are sent.
            if (Party.Draft.IsEmpty && !Party.ChosenSeat.HasValue && !lobby.IsSending)
                LoadLobbyParty();
            if (lobby.State.Fight != null && LobbyRunner.OpenedFight != lobby.State.Fight.Id)
            {
                OpenOnlineFight();
                return;
            }
        }
        if (_lobby != null && _showCurrent == ShowLobby)
            _lobby.Refresh(lobby);
    }

    private void LoadLobbyParty()
    {
        _isLoadingParty = true;
        Party.Load(_heardLobby.State.Group.members.Select(member => member.Copy()));
        _isLoadingParty = false;
    }

    // Tells the others which heroes sat down, changed or left.
    private void SendParty()
    {
        if (_isLoadingParty)
            return;

        IReadOnlyList<PartyMember> online = _heardLobby.State.Group.members;
        foreach (PartyMember member in online.Where(member => Party.GetMember(member.seat) == null))
            _heardLobby.Send(LobbyEntryKind.Remove, new LobbySeat { seat = member.seat });
        foreach (PartyMember member in Party.Members.Where(member => !member.IsSameAs(online.FirstOrDefault(other => other.seat == member.seat))))
            _heardLobby.Send(LobbyEntryKind.Hero, member);
    }

    private void ShowGroupsOrLobby()
    {
        if (_heardLobby != null)
            ShowLobby();
        else
            ShowGroups(ShowOverview);
    }

    private void ShowLobby()
    {
        _showCurrent = ShowLobby;
        _lobby.Refresh(_heardLobby);
        ShowOnly(_lobby);
    }

    private void ShowLobbyDeck(PartyMember hero)
    {
        List<PartyMember> party = _heardLobby.State.Group.members.Select(member => member.Copy()).ToList();
        _lobbyDeck = party.Find(member => member.seat == hero.seat);
        _showCurrent = () => ShowLobbyDeck(hero);
        _decks.Refresh(party, Rank, ShowLobby, decks => ShowLobby(), _lobbyDeck);
        ShowOnly(_decks);
    }

    private void SaveDecks()
    {
        if (_heardLobby != null)
            _heardLobby.Send(LobbyEntryKind.Hero, _lobbyDeck);
        else
            SaveParty();
    }

    private void StartOnlineFight(CampaignData campaign, BossData boss, Difficulty difficulty)
    {
        if (Party.IsEmpty)
        {
            ShowTable(ShowLobby);
            _popup.ShowMessage("Wer kämpft?", "Nehmt zuerst Platz am Tisch.");
            return;
        }

        PartyMember unready = Party.Members.FirstOrDefault(member => !member.usesPrintedCards && !HeroDeck.IsBigEnough(HeroDeck.Build(member, cardDatabase.Cards, Rank)));
        ShowLobby();
        if (unready != null)
        {
            _popup.ShowMessage("Deck zu klein", $"{(string.IsNullOrWhiteSpace(unready.name) ? GameText.GetName(unready.hero, unready.heroClass) : unready.name)} braucht mindestens {HeroDeck.SmallestDeck} Karten.");
            return;
        }
        _heardLobby.Send(LobbyEntryKind.Start, new LobbyFightStart
        {
            boss = boss.name,
            bossRank = boss.rank,
            campaign = campaign.name,
            difficulty = difficulty,
            seed = UnityEngine.Random.Range(1, int.MaxValue),
            onlyNecessaryMessages = _settings.OnlyNecessaryMessages
        });
    }

    private void OpenOnlineFight()
    {
        LobbyFight fight = _heardLobby.State.Fight;
        LobbyRunner.OpenedFight = fight.Id;
        CampaignData campaign = library.campaigns.FirstOrDefault(entry => entry.name == fight.Start.campaign);
        BossData boss = library.campaigns.SelectMany(entry => entry.bosses).Select(entry => entry.boss).FirstOrDefault(entry => entry != null && entry.name == fight.Start.boss);
        if (boss == null)
        {
            _popup.ShowMessage("Unbekannter Boss", "Die anderen spielen eine neuere Version des Spiels. Lade die Seite neu.");
            return;
        }

        GameScenes.OpenFight(new FightRequest
        {
            Lobby = _heardLobby,
            OnlineFight = fight,
            Party = Party,
            GroupId = _groups.Active?.id,
            Rank = fight.Rank,
            HeroCards = _heroCards,
            Campaign = campaign,
            Boss = boss,
            Difficulty = fight.Start.difficulty
        });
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
        foreach (MenuScreen screen in new MenuScreen[] { _overview, _groupList, _group, _table, _bossList, _bossInfo, _decks, _lobby })
            screen.SetActive(screen == visible);
    }

    private void StartFight(CampaignData campaign, BossData boss, Difficulty difficulty)
    {
        if (_heardLobby != null)
        {
            StartOnlineFight(campaign, boss, difficulty);
            return;
        }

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
