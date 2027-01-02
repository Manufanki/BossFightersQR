using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The menu before a fight: overview, groups, table, bosses of a campaign, boss information.
// Exactly one screen is visible; only a fight needs a group with heroes at the table. Views are
// rebuilt whenever PanelRenderer reloads its UI tree.
[RequireComponent(typeof(PanelRenderer))]
public partial class MenuHUD : MonoBehaviour
{
    [SerializeField] private CampaignLibrary library;
    [SerializeField] private CardDatabase cardDatabase;
    [SerializeField] private HeroCardDatabase heroCardDatabase;
    [SerializeField] private ReferenceCardDatabase referenceCards;
    [SerializeField] private QRCodeReader qrCodeReader;
    [Tooltip("The fight screen, for the preview of the boss editor.")]
    [SerializeField] private VisualTreeAsset fightScreen;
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
    private QuickGameScreen _quickGame;
    private MyBossesScreen _myBosses;
    private BossEditorScreen _bossEditor;
    private MonsterBuilder _monsterBuilder;
    private CommunityScreen _community;
    private MyCardsScreen _myCards;
    private CardEditorScreen _cardEditor;
    private CardLibraryScreen _cardLibrary;
    private CardStore _cardStore;
    private CardCollection _cardCollection;
    private QuickItems _quickItems;
    private CardPictures _cardPictures;
    private CardPrinter _cardPrinter;
    private BossStore _bossStore;
    private BossPictures _bossPictures;
    private FightPreview _fightPreview;
    private string _invitation;
    // Shown once, after the players have been at Google.
    private SignInResult _signIn;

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
        GameLanguage.Apply();
        library = TranslatedCampaigns.Get(library);
        // Before the scaling changes for this screen. Panels cannot be created while others are loading.
        _fightPreview = FightPreview.Create(fightScreen, _panelRenderer.panelSettings, () => CreateTrialParty(0).CreatePlayers(0, _heroCards));
        _cardPrinter = CardPrinter.Create(_panelRenderer.panelSettings);
        _panel = new ResponsivePanel(_panelRenderer, portraitResolution, phoneLandscapeResolution);

        _heroCards = new HeroCardRegistry(heroCardDatabase != null ? heroCardDatabase.Cards : new List<HeroCardData>());
        _groups = new GroupStore();
        OldSaveImport.Run(_groups, library.campaigns.SelectMany(campaign => campaign.bosses).Select(entry => entry.boss).Distinct());
        SeatActiveGroup();
        _bossStore = new BossStore();
        _bossPictures = new BossPictures(_bossStore, FindStandardBoss);
        _cardStore = new CardStore();
        _cardPictures = new CardPictures(_cardStore, name => GameDeck.FirstOrDefault(card => card != null && card.name == name));
        _cardCollection = new CardCollection();
        _quickItems = new QuickItems(GameDeck, _cardStore, _cardPictures, _cardCollection);
        CreateCampaignStores();
        Party.OnChanged += SaveParty;
        _invitation = LobbyRunner.TakeInvitation();
        CommunityServer.Service.Return(HandleSignIn);

        // After a fight the group continues its campaign.
        _afterGroup = ShowOverview;
        FightRequest lastFight = FightRequest.Current;
        // A boss or card that was opened from a campaign leads back there.
        _place = lastFight?.Place;
        if (lastFight != null && lastFight.IsStageTrial)
            _showCurrent = () => ShowCampaignEditor(lastFight.Place);
        else if (lastFight?.Run != null)
            _showCurrent = () => ReturnToCampaign(lastFight);
        else if (lastFight?.TestCard != null)
            _showCurrent = () => ReturnToCard(lastFight);
        else if (lastFight != null && CustomBoss.IsCustom(lastFight.Boss))
            _showCurrent = () => ReturnToCustomBoss(lastFight);
        else if (lastFight?.Campaign != null)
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
        _bossPictures.Dispose();
        _cardPictures.Dispose();
        _storyPictures.Dispose();
        if (_cardPrinter != null)
            Destroy(_cardPrinter.gameObject);
        if (_fightPreview != null)
            Destroy(_fightPreview.gameObject);
    }

    private void HandleUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
    {
        if (_uiVersion == version)
            return;

        _uiVersion = version;
        _root = root;
        UiTexts.Translate(root);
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

        var settings = new SettingsView(_root, _settings, CreatePlayers, onLanguage: ChangeLanguage);
        _popup = new MenuPopup(_root);
        IReadOnlyList<CardData> cards = GameDeck;
        _overview = new OverviewScreen(_root, library, _groups, ShowGroupsOrLobby, OpenQuickGame, ShowBossList, ShowMyBosses, ShowMyCards, ShowCardLibrary, ShowCommunity,
            ShowMyCampaigns, OpenCommunityCampaigns, CreateBegunCampaigns);
        _groupList = new GroupListScreen(_root, _groups, () => _afterGroup(), ChooseGroup, EditGroup, JoinLobby);
        _group = new GroupScreen(_root, _groups, _heroCards, CreatePlayers, _popup, LeaveGroup, () => ShowTable(ShowGroup), OpenLobby, () => _afterGroup());
        _table = new TableScreen(_root, Party, () => Rank, _heroCards, new HeroCardStore(), new CardRegistry(cards), qrCodeReader,
            _popup, () => _afterTable());
        _bossList = new BossListScreen(_root, _groups, ShowOverview, ShowBossInfo, settings.Open);
        bool canAnalyze = cardDatabase != null && heroCardDatabase != null && referenceCards != null;
        BossAnalysisView analysis = canAnalyze ? new BossAnalysisView(_root, GetSimulationCards, () => Party.Members, () => _run != null ? _run.Rank : _groups.Active?.rank, GetChosenItems) : null;
        _bossInfo = new BossInfoScreen(_root, _groups, analysis, ShowBossList, StartFight);
        _decks = new DeckScreen(_root, cards, SaveDecks, settings.Open);
        _lobby = new LobbyScreen(_root, _popup, LeaveLobby, () => ShowTable(ShowLobby), ShowLobbyDeck, ShowOverview, OpenOnlineFight);
        var sheet = new EditorSheet(_root);
        _monsterBuilder = new MonsterBuilder(_root, _bossPictures.GetScene);
        var editor = new EditorSetup
        {
            Store = _bossStore, Pictures = _bossPictures, Templates = StandardBosses, GetCards = GetSimulationCards, GetMembers = () => Party.Members,
            Preview = _fightPreview, Builder = _monsterBuilder, FindCampaigns = _campaignStore.FindUsers, OnBack = LeaveBossEditor, OnTrial = StartTrial
        };
        _quickGame = new QuickGameScreen(_root, GetSimulationCards, () => Rank, FindStandardBoss, _quickItems, ShowOverview, ShowQuickMonster);
        _myBosses = new MyBossesScreen(_root, editor, sheet, CommunityServer.Service, () => Rank, ShowOverview, ShowBossEditor, boss => ShowBossInfo(MyBossesCampaign, boss.Data));
        _bossEditor = new BossEditorScreen(_root, editor, sheet);
        _community = new CommunityScreen(_root, CommunityServer.Service, _bossStore, sheet, _bossPictures, FindStandardBoss, ShowOverview, OpenCommunityBoss, ShowBossEditor);
        var cardEditor = new CardEditorSetup
        {
            Store = _cardStore, Pictures = _cardPictures, Cards = cards, GetBosses = GetTrialBosses, Printer = _cardPrinter, Service = CommunityServer.Service, FindCampaigns = _campaignStore.FindUsers, OnBack = LeaveCardEditor, OnTrial = StartCardTrial
        };
        _myCards = new MyCardsScreen(_root, cardEditor, sheet, ShowOverview, ShowCardEditor);
        _cardEditor = new CardEditorScreen(_root, cardEditor, sheet);
        _cardLibrary = new CardLibraryScreen(_root, new CardLibrarySetup
        {
            Service = CommunityServer.Service, Collection = _cardCollection, Cards = cards, Printer = _cardPrinter, OnBack = ShowOverview
        }, sheet);
        UiView[] campaignViews = BuildCampaignViews(sheet, settings.Open);
        // The editors save before their window closes for good.
        _views.AddRange(campaignViews);
        _views.AddRange(new UiView[] { _quickGame, _myBosses, _community, _bossEditor, _myCards, _cardEditor, _cardLibrary, sheet, _monsterBuilder });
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
        ShowSignIn();

        // In a campaign the story comes first.
        if (_run == null)
            ShowRankNews();
    }

    private void ShowRankNews()
    {
        if (_rankNews != null)
            _popup.ShowMessage(Texts.Get("Neuer Rang"), _rankNews);
        _rankNews = null;
    }

    // Nearly every text on the screen changes, so the menu starts anew.
    private void ChangeLanguage(Language language)
    {
        if (language == Texts.Language)
            return;
        GameLanguage.Choose(language);
        // Both refer to bosses in the old language.
        FightRequest.Current = null;
        QuickMonster.Forget();
        GameScenes.OpenMenu();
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

    private IReadOnlyList<CardData> GameDeck => cardDatabase != null ? cardDatabase.Cards : new List<CardData>();

    private int Rank => _run != null ? _run.Rank : _groups.Active?.rank ?? 0;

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
            _popup.ShowMessage(Texts.Get("Online spielen"), Texts.Get("Der Server für Online-Lobbys ist noch nicht eingerichtet."));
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
        if (_run != null)
            _run.SaveDecks();
        else if (_heardLobby != null)
            _heardLobby.Send(LobbyEntryKind.Hero, _lobbyDeck);
        else
            SaveParty();
    }

    private void StartOnlineFight(CampaignData campaign, BossData boss, Difficulty difficulty)
    {
        if (CustomBoss.IsCustom(boss))
        {
            _popup.ShowMessage(Texts.Get("Online spielen"), Texts.Get("Gegen selbst gebaute Bosse geht das noch nicht. In der Lobby könnt ihr gegen die Bosse des Spiels kämpfen."));
            return;
        }

        if (Party.IsEmpty)
        {
            ShowTable(ShowLobby);
            _popup.ShowMessage(Texts.Get("Wer kämpft?"), Texts.Get("Nehmt zuerst Platz am Tisch."));
            return;
        }

        PartyMember unready = Party.Members.FirstOrDefault(member => !member.usesPrintedCards && !HeroDeck.IsBigEnough(HeroDeck.Build(member, cardDatabase.Cards, Rank)));
        ShowLobby();
        if (unready != null)
        {
            _popup.ShowMessage(Texts.Get("Deck zu klein"), Texts.Format($"{(string.IsNullOrWhiteSpace(unready.name) ? GameText.GetName(unready.hero, unready.heroClass) : unready.name)} braucht mindestens {HeroDeck.SmallestDeck} Karten."));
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
            _popup.ShowMessage(Texts.Get("Unbekannter Boss"), Texts.Get("Die anderen spielen eine neuere Version des Spiels. Lade die Seite neu."));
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
        LeaveCampaign();
        _showCurrent = ShowOverview;
        _overview.Refresh();
        ShowOnly(_overview);
    }

    private void ShowBossList(CampaignData campaign)
    {
        if (campaign == _runCampaign)
        {
            ShowMap();
            return;
        }
        if (campaign == _myBossesCampaign)
        {
            ShowMyBosses();
            return;
        }
        if (campaign == QuickMonster.Current?.Campaign)
        {
            ShowQuickGame();
            return;
        }
        if (campaign.name == CommunityCampaignName)
        {
            ShowCommunity();
            return;
        }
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

    // The other devices of a lobby do not know the monster.
    private void OpenQuickGame()
    {
        if (_heardLobby != null)
            _popup.ShowMessage(Texts.Get("Schnelles Spiel"), Texts.Get("Online geht das noch nicht. In der Lobby könnt ihr gegen die Bosse des Spiels kämpfen."));
        else
            ShowQuickGame();
    }

    private void ShowQuickGame()
    {
        _showCurrent = ShowQuickGame;
        _quickGame.Refresh();
        ShowOnly(_quickGame);
    }

    private void ShowQuickMonster() => ShowBossInfo(QuickMonster.Current.Campaign, QuickMonster.Current.Boss);

    // The bosses of the players behave like one more campaign.
    private CampaignData _myBossesCampaign;
    private CampaignData MyBossesCampaign
    {
        get
        {
            if (_myBossesCampaign == null)
            {
                _myBossesCampaign = ScriptableObject.CreateInstance<CampaignData>();
                _myBossesCampaign.name = "MyBosses";
                _myBossesCampaign.title = Texts.Get("Meine Bosse");
            }
            return _myBossesCampaign;
        }
    }

    private IReadOnlyList<BossData> StandardBosses => library.campaigns.SelectMany(campaign => campaign.bosses).Select(entry => entry.boss)
        .Where(boss => boss != null && boss.attacks.Count > 0).Distinct().ToList();

    private BossData FindStandardBoss(string name) => StandardBosses.FirstOrDefault(boss => boss.name == name);

    private const string CommunityCampaignName = "Community";
    private static BossPictures _communityPictures;

    private void ShowCommunity()
    {
        _showCurrent = ShowCommunity;
        ShowOnly(_community);
        _community.Refresh();
    }

    // Only one of them is kept, because their pictures need a lot of memory.
    private void OpenCommunityBoss(LoadedBoss loaded)
    {
        ForgetCommunityBoss();
        _communityPictures = new BossPictures(loaded.ReadPicture, FindStandardBoss);
        _communityPictures.Apply(loaded.Boss);
        _communityPictures.Dispose();
        var campaign = ScriptableObject.CreateInstance<CampaignData>();
        campaign.name = CommunityCampaignName;
        campaign.title = Texts.Get("Alle Bosse");
        ShowBossInfo(campaign, loaded.Boss.Data);
    }

    private void ForgetCommunityBoss()
    {
        _communityPictures?.DisposeAll();
        _communityPictures = null;
    }

    private void HandleSignIn(SignInResult result)
    {
        _signIn = result;
        if (_root != null && _myBosses != null)
            ShowSignIn();
    }

    private void ShowSignIn()
    {
        SignInResult result = _signIn;
        _signIn = null;
        if (result == null)
            return;
        if (result.Note.StartsWith(CampaignUploadWindow.NotePrefix))
        {
            ShowCampaignSignIn(result);
            return;
        }
        if (result.Note.StartsWith(CardUploadWindow.NotePrefix))
        {
            ShowCardSignIn(result);
            return;
        }
        ShowMyBosses();
        if (!result.IsSignedIn)
            _popup.ShowMessage(Texts.Get("Anmelden"), Texts.Get("Die Anmeldung hat nicht geklappt. Versucht es noch einmal."));
        else if (result.Note.Length > 0)
            _myBosses.ContinueUpload(result.Note);
    }

    private void ShowCardSignIn(SignInResult result)
    {
        ShowMyCards();
        if (!result.IsSignedIn)
            _popup.ShowMessage(Texts.Get("Anmelden"), Texts.Get("Die Anmeldung hat nicht geklappt. Versucht es noch einmal."));
        else
            _myCards.ContinueUpload(result.Note.Substring(CardUploadWindow.NotePrefix.Length));
    }

    private void ShowMyBosses()
    {
        _place = null;
        _showCurrent = ShowMyBosses;
        ShowOnly(_myBosses);
        _myBosses.Refresh();
    }

    private void ShowBossEditor(CustomBoss boss)
    {
        _showCurrent = () => ShowBossEditor(boss);
        ShowOnly(_bossEditor);
        _bossEditor.Refresh(boss);
    }

    private void ShowMyCards()
    {
        _place = null;
        _showCurrent = ShowMyCards;
        ShowOnly(_myCards);
        _myCards.Refresh();
    }

    private void ShowCardLibrary()
    {
        _showCurrent = ShowCardLibrary;
        ShowOnly(_cardLibrary);
        _cardLibrary.Refresh();
    }

    private void ShowCardEditor(CustomCard card)
    {
        _showCurrent = () => ShowCardEditor(card);
        ShowOnly(_cardEditor);
        _cardEditor.Refresh(card);
    }

    private void ReturnToCard(FightRequest fight)
    {
        if (_cardStore.Find(fight.TestCard) is CustomCard card)
            ShowCardEditor(card);
        else
            ShowMyCards();
    }

    // After a trial the work goes on, after a real fight the list is next.
    private void ReturnToCustomBoss(FightRequest fight)
    {
        CustomBoss boss = _bossStore.Bosses.FirstOrDefault(entry => entry.Data.name == fight.Boss.name);
        if (QuickMonster.Is(fight.Boss))
            ShowQuickGame();
        else if (fight.Campaign != null && fight.Campaign.name == CommunityCampaignName)
            ShowCommunity();
        else if (fight.IsTrial && boss != null)
            ShowBossEditor(boss);
        else
            ShowMyBosses();
    }

    // Virtual cards, so nobody has to get up for a test. Without heroes at the table two others fight.
    private void StartTrial(CustomBoss boss, Difficulty difficulty)
    {
        int rank = Mathf.Max(Rank, Mathf.Clamp(boss.Data.rank - 1, 0, HeroGroup.MaxRank));
        OpenTrial(CreateTrialParty(rank), rank, boss.Data, difficulty, null);
    }

    // The group needs enough rank for the card, and somebody who may use it.
    private void StartCardTrial(CustomCard card, BossData boss)
    {
        CardData data = card.Data;
        int rank = Mathf.Clamp(Mathf.Max(Rank, boss.rank - 1, data.isItem ? data.fromRank : data.lootStars), 0, HeroGroup.MaxRank);
        if (_bossStore.Bosses.FirstOrDefault(entry => entry.Data == boss) is CustomBoss own)
            _bossPictures.Apply(own);
        OpenTrial(CreateTrialParty(rank, data.isItem ? data.heroType : HeroType.All), rank, boss, Difficulty.Advanced, data);
    }

    private IReadOnlyList<BossData> GetTrialBosses() =>
        StandardBosses.Concat(_bossStore.Bosses.Select(boss => boss.Data).Where(boss => BossCheck.Run(boss).Count == 0)).ToList();

    private void OpenTrial(Party party, int rank, BossData boss, Difficulty difficulty, CardData card)
    {
        GameScenes.OpenFight(new FightRequest
        {
            Party = party,
            Rank = rank,
            HeroCards = _heroCards,
            Decks = party.Members.Select(member => (IReadOnlyList<CardData>)HeroDeck.Build(member, cardDatabase.Cards, rank)).ToList(),
            Boss = boss,
            Difficulty = difficulty,
            IsTrial = true,
            TestCard = card,
            Place = _place
        });
    }

    private Party CreateTrialParty(int rank, HeroType needed = HeroType.All)
    {
        var party = new Party();
        List<PartyMember> own = Party.Members.Where(member => member.HasCards).Select(member => member.Copy()).ToList();
        bool isReady = own.Count >= 2 && (needed == HeroType.All || own.Exists(member => member.hero == needed)) && own.All(member => HeroDeck.IsBigEnough(HeroDeck.Build(member, cardDatabase.Cards, rank)));
        if (!isReady)
        {
            own = new List<PartyMember>
            {
                new PartyMember { hero = needed == HeroType.All || needed == HeroType.Elf ? HeroType.Dwarf : needed, heroClass = ClassType.Warrior, seat = 0 },
                new PartyMember { hero = HeroType.Elf, heroClass = ClassType.Mage, seat = 3 }
            };
            for (int stars = 1; stars <= rank; stars++)
            {
                List<CardData> loot = HeroDeck.GetLoot(cardDatabase.Cards, stars);
                for (int i = 0; i < own.Count && i < loot.Count; i++)
                    own[i].loot.Add(loot[i].name);
            }
        }
        foreach (PartyMember member in own)
            member.usesPrintedCards = false;
        party.Load(own);
        return party;
    }

    private void ShowOnly(MenuScreen visible)
    {
        foreach (MenuScreen screen in new MenuScreen[] { _overview, _groupList, _group, _table, _bossList, _bossInfo, _decks, _lobby, _quickGame, _myBosses, _community, _bossEditor, _myCards, _cardEditor, _cardLibrary, _map, _story, _myCampaigns, _communityCampaigns, _campaignEditor })
            screen.SetActive(screen == visible);
    }

    private void StartFight(CampaignData campaign, BossData boss, Difficulty difficulty)
    {
        if (campaign == _runCampaign)
        {
            StartStage(difficulty);
            return;
        }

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
            _popup.ShowMessage(Texts.Get("Wer kämpft?"), Texts.Format($"Nehmt zuerst Platz am Tisch. „{_groups.Active.name}“ merkt sich eure Helden für das nächste Mal."));
            return;
        }

        if (_settings.VirtualCards)
            ShowDecks(campaign, boss, difficulty);
        else
            OpenFight(campaign, boss, difficulty, null);
    }

    // Null if the heroes have the items of their rank.
    private IReadOnlyList<CardData> GetChosenItems(BossData boss)
    {
        if (_run != null)
            return _run.Plan.choosesItems ? _run.Items : null;
        return QuickMonster.Is(boss) ? _quickItems.GetChosen(Rank) : null;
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
            Items = GetChosenItems(boss),
            Campaign = campaign,
            Boss = boss,
            Difficulty = difficulty
        });
    }

    // Null if the fight did not raise the rank.
    private string DescribeNewRank(FightRequest fight)
    {
        if (fight.Run != null)
            return fight.IsTrial || fight.Run.Rank <= fight.Rank ? null : DescribeNewRank(fight.Run.Plan.title, fight.Party, fight.Rank, fight.Run.Rank, true);
        HeroGroup group = _groups.Find(fight.GroupId);
        return group == null || group.rank <= fight.Rank ? null : DescribeNewRank(group.name, Party, fight.Rank, group.rank);
    }

    private string DescribeNewRank(string name, Party party, int before, int now, bool isCampaign = false)
    {
        IEnumerable<string> newCards = party.Members.SelectMany(member => new[]
        {
            (before: _heroCards.GetCard(member.hero, before), now: _heroCards.GetCard(member.hero, now)),
            (before: _heroCards.GetCard(member.heroClass, before), now: _heroCards.GetCard(member.heroClass, now))
        }).Where(change => change.now != change.before).Select(change => Texts.Format($"„{change.now.Title}“ statt „{change.before.Title}“")).Distinct();
        string swap = string.Join("\n", newCards);
        return (isCampaign ? Texts.Format($"In „{name}“ haben die Helden jetzt Rang {now}.") : Texts.Format($"„{name}“ hat jetzt Rang {now}.")) + (swap.Length > 0 ? Texts.Format($"\n\nTauscht eure Karten:\n{swap}") : string.Empty);
    }
}
