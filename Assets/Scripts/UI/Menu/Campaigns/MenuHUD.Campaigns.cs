using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The campaigns of the players in the menu: the way from stage to stage, and the screens to build
// them. The rules of a campaign are in CampaignRun.
public partial class MenuHUD
{
    private CampaignStore _campaignStore;
    private CampaignProgressStore _campaignProgress;
    private PictureCache _storyPictures;
    private CampaignEditorSetup _campaignSetup;
    private CampaignCovers _covers;

    private CampaignMapScreen _map;
    private StoryScreen _story;
    private MyCampaignsScreen _myCampaigns;
    private CommunityCampaignsScreen _communityCampaigns;
    private CampaignEditorScreen _campaignEditor;

    // The campaign that is being played, and how the other screens see it.
    private CampaignRun _run;
    private CampaignData _runCampaign;
    private int _stage;
    private Action _leaveMap;

    // Where the boss editor and the card editor lead back to. Null if they were opened on their own.
    private CampaignPlace _place;

    private void CreateCampaignStores()
    {
        _campaignStore = new CampaignStore();
        _campaignProgress = new CampaignProgressStore();
        _storyPictures = new PictureCache(_campaignStore.ReadPicture);
    }

    private UiView[] BuildCampaignViews(EditorSheet sheet, Action openSettings)
    {
        _covers?.Clear();
        _covers = new CampaignCovers(CommunityServer.Service, FindStandardBoss);
        _campaignSetup = new CampaignEditorSetup
        {
            Store = _campaignStore, Bosses = _bossStore, Cards = _cardStore, BossPictures = _bossPictures, CardPictures = _cardPictures, StandardBosses = StandardBosses,
            StandardCampaigns = library.campaigns, GameCards = GameDeck, GetSimulation = GetSimulationCards, Open = OpenContent, Printer = _cardPrinter, Service = CommunityServer.Service,
            OnBack = ShowMyCampaigns, OnPlay = campaign => OpenCampaign(OpenContent(campaign), ShowMyCampaigns), OnTryOut = TryOutCampaign, OnTrial = StartStageTrial, OnShowStory = ShowStoryOfEditor,
            OnEditBoss = (place, boss) =>
            {
                ShowBossEditor(boss);
                _place = place;
            },
            OnEditCard = (place, card) =>
            {
                ShowCardEditor(card);
                _place = place;
            }
        };
        _map = new CampaignMapScreen(_root, () => _leaveMap(), openSettings, ShowIntro, () => _campaignSetup.Print(_run.Content, sheet), () => ShowTable(ReturnFromTable), EnterStage);
        _story = new StoryScreen(_root);
        _myCampaigns = new MyCampaignsScreen(_root, _campaignSetup, sheet, ShowOverview, campaign => ShowCampaignEditor(new CampaignPlace { Campaign = campaign.Id }));
        _communityCampaigns = new CommunityCampaignsScreen(_root, _campaignSetup, sheet, ShowOverview, content => OpenCampaign(content, ShowCommunityCampaigns), campaign => ShowCampaignEditor(new CampaignPlace { Campaign = campaign.Id }));
        _campaignEditor = new CampaignEditorScreen(_root, _campaignSetup, sheet);
        return new UiView[] { _campaignEditor, _myCampaigns, _communityCampaigns, _map, _story };
    }

    // A campaign of this device. Its bosses and cards come from their editors.
    private CampaignContent OpenContent(CustomCampaign campaign) => new CampaignContent(campaign.Id, campaign.Plan, new CampaignSources
    {
        FindStandardBoss = FindStandardBoss, GameCards = GameDeck, FindBoss = _bossStore.FindByName, FindCard = _cardStore.FindByName,
        BossPictures = _bossPictures, CardPictures = _cardPictures, StoryPictures = _storyPictures
    });

    // What the group has begun, for the overview.
    private IEnumerable<BannerCard> CreateBegunCampaigns()
    {
        _covers.Clear();
        if (_groups.Active == null)
            return Enumerable.Empty<BannerCard>();
        var cards = new List<BannerCard>();
        foreach (CampaignProgress progress in _campaignProgress.GetAll(_groups.Active.id))
        {
            CustomCampaign own = _campaignStore.Find(progress.campaign);
            if (own == null && !progress.isOnline)
                continue;
            BannerCard card;
            if (own != null)
            {
                CampaignContent content = OpenContent(own);
                var run = new CampaignRun(content, progress, Party.Members, null);
                card = CampaignBanner.Create(own.Plan.title, content.GetImage(own.Plan.cover, null, true), () => OpenCampaign(content, ShowOverview), DescribeStage(run.Current, own.Plan.stages.Count));
            }
            else
                card = _covers.Create(progress.title, progress.picture, progress.banner, () => LoadCampaign(progress), DescribeStage(progress.stage, progress.stages));
            card.name = "begun-campaign-card";
            cards.Add(card.WithStar(progress.rank));
        }
        return cards;
    }

    private static string DescribeStage(int stage, int count) => stage >= count ? Texts.Get("Geschafft!") : Texts.Format($"Etappe {stage + 1} von {count}");

    private void LoadCampaign(CampaignProgress progress)
    {
        _popup.ShowMessage(progress.title, Texts.Get("Die Kampagne wird geladen …"));
        CampaignLoader.Load(CommunityServer.Service, progress.campaign, FindStandardBoss, GameDeck, (content, error) =>
        {
            // The players may have gone somewhere else, or the whole menu is gone.
            if (this == null || _showCurrent != ShowOverview || !_popup.IsOpen)
            {
                content?.DisposePictures();
                return;
            }
            if (content == null)
            {
                _popup.ShowMessage(Texts.Get("Das ging nicht"), CampaignErrors.Describe(error));
                return;
            }
            _popup.Close();
            content.Banner = progress.banner;
            OpenCampaign(content, ShowOverview);
        });
    }

    private void OpenCampaign(CampaignContent content, Action leave)
    {
        if (RefuseOnline())
        {
            if (content.IsOnline)
                content.DisposePictures();
            return;
        }
        // Somebody has to remember how far they got.
        if (_groups.Active == null)
        {
            _groups.Create();
            SeatActiveGroup();
        }
        CampaignProgress progress = _campaignProgress.Find(_groups.Active.id, content.Id) ?? CampaignRun.CreateProgress(content, _groups.Active.id);
        BeginRun(new CampaignRun(content, progress, Party.Members, _campaignProgress.Save), leave);
    }

    private bool RefuseOnline()
    {
        if (_heardLobby != null)
            _popup.ShowMessage(Texts.Get("Online spielen"), Texts.Get("Kampagnen von Spielern gehen online noch nicht. In der Lobby könnt ihr gegen die Bosse des Spiels kämpfen."));
        return _heardLobby != null;
    }

    private void BeginRun(CampaignRun run, Action leave)
    {
        SetRun(run, leave);
        if (!run.Progress.sawIntro && run.Plan.intro.Count > 0)
            ShowIntro();
        else
            ShowMap();
    }

    private void SetRun(CampaignRun run, Action leave)
    {
        _run = run;
        _leaveMap = leave;
        _runCampaign = ScriptableObject.CreateInstance<CampaignData>();
        _runCampaign.name = "CampaignRun";
        _runCampaign.title = run.Plan.title;
    }

    private void LeaveCampaign()
    {
        if (_run != null && _run.Content.IsOnline)
            _run.Content.DisposePictures();
        _run = null;
        _runCampaign = null;
        _place = null;
    }

    private void ShowStory(StoryShow show)
    {
        _showCurrent = () => ShowStory(show);
        _story.Refresh(show);
        ShowOnly(_story);
    }

    private void ShowIntro() => ShowStory(StoryShow.ForIntro(_run.Content, () =>
    {
        _run.SawIntro();
        ShowMap();
    }));

    private void ShowMap()
    {
        _showCurrent = ShowMap;
        ShowOnly(_map);
        _map.Refresh(_run);
        ShowRankNews();
    }

    private void ReturnFromTable()
    {
        _run.Seat(Party.Members);
        ShowMap();
    }

    private void EnterStage(int stage)
    {
        _stage = stage;
        if (_run.Plan.stages[stage].before.Count > 0)
            ShowStory(StoryShow.Before(_run.Content, stage, ShowStage));
        else
            ShowStage();
    }

    private void ShowStage()
    {
        _showCurrent = ShowStage;
        _bossInfo.Refresh(_runCampaign, _run.Content.PrepareBoss(_run.Plan.stages[_stage]), _run, _stage);
        ShowOnly(_bossInfo);
    }

    private void StartStage(Difficulty difficulty)
    {
        if (_run.Party.IsEmpty)
        {
            ShowTable(() =>
            {
                _run.Seat(Party.Members);
                ShowStage();
            });
            _popup.ShowMessage(Texts.Get("Wer kämpft?"), Texts.Format($"Nehmt zuerst Platz am Tisch. „{_groups.Active.name}“ merkt sich eure Helden für das nächste Mal."));
        }
        else if (_settings.VirtualCards || _run.IsTrial)
            ShowStageDecks(difficulty);
        else
            OpenStageFight(difficulty, null);
    }

    private void ShowStageDecks(Difficulty difficulty)
    {
        _showCurrent = () => ShowStageDecks(difficulty);
        _decks.Refresh(_run.Party.Members, HeroGroup.MaxRank, ShowStage, decks => OpenStageFight(difficulty, decks), null, _run.Cards);
        ShowOnly(_decks);
    }

    private void OpenStageFight(Difficulty difficulty, IReadOnlyList<IReadOnlyList<CardData>> decks) => GameScenes.OpenFight(new FightRequest
    {
        Party = _run.Party, GroupId = _run.Progress.group, Rank = _run.Rank, HeroCards = _heroCards, Decks = decks, Campaign = _runCampaign,
        Boss = _run.Content.PrepareBoss(_run.Plan.stages[_stage]), Difficulty = difficulty, Run = _run, Stage = _stage
    });

    // After a victory the story goes on, after a defeat the group is where it was.
    private void ReturnToCampaign(FightRequest fight)
    {
        CampaignRun run = fight.Run;
        CustomCampaign own = _campaignStore.Find(run.Content.Id);
        if (own == null && !run.Content.IsOnline)
        {
            ShowMyCampaigns();
            return;
        }
        // Bosses and pictures of this device belong to the editors, which are new after a fight.
        Action leave = ShowOverview;
        if (run.IsTrial)
            leave = () => ShowCampaignEditor(run.Place);
        SetRun(run.With(run.Content.IsOnline ? run.Content : OpenContent(own), Party.Members, _campaignProgress.Save), leave);
        if (fight.IsWon && fight.Stage < _run.Plan.stages.Count && _run.Plan.stages[fight.Stage].after.Count > 0)
            ShowStory(StoryShow.After(_run.Content, fight.Stage, ShowMap));
        else
            ShowMap();
    }

    private void TryOutCampaign(CampaignPlace place, int start)
    {
        if (RefuseOnline())
            return;
        CampaignRun run = CreateTrialRun(place, start);
        Action leave = () => ShowCampaignEditor(place);
        if (start == 0)
        {
            BeginRun(run, leave);
            return;
        }
        SetRun(run, leave);
        EnterStage(start);
    }

    private CampaignRun CreateTrialRun(CampaignPlace place, int stage)
    {
        CampaignContent content = OpenContent(_campaignStore.Find(place.Campaign));
        return CampaignRun.CreateTrial(content, place, CreateTrialParty(content.GetRank(stage)).Members, stage);
    }

    // Only the fight, without a story.
    private void StartStageTrial(CampaignPlace place, int stage)
    {
        if (RefuseOnline())
            return;
        CampaignRun run = CreateTrialRun(place, stage);
        GameScenes.OpenFight(new FightRequest
        {
            Party = run.Party, Rank = run.Rank, HeroCards = _heroCards, Decks = run.Party.Members.Select(member => (IReadOnlyList<CardData>)HeroDeck.Build(member, run.Cards, HeroGroup.MaxRank)).ToList(),
            Boss = run.Content.PrepareBoss(run.Plan.stages[stage]), Difficulty = Difficulty.Advanced, Run = run, Stage = stage, IsTrial = true, IsStageTrial = true, Place = place
        });
    }

    private void ShowStoryOfEditor(CampaignPlace place, StoryShow show)
    {
        show.OnDone = () => ShowCampaignEditor(place);
        ShowStory(show);
    }

    private void ShowMyCampaigns()
    {
        LeaveCampaign();
        _showCurrent = ShowMyCampaigns;
        ShowOnly(_myCampaigns);
        _myCampaigns.Refresh();
    }

    private void OpenCommunityCampaigns()
    {
        if (!RefuseOnline())
            ShowCommunityCampaigns();
    }

    private void ShowCommunityCampaigns()
    {
        LeaveCampaign();
        _showCurrent = ShowCommunityCampaigns;
        ShowOnly(_communityCampaigns);
        _communityCampaigns.Refresh();
    }

    private void ShowCampaignEditor(CampaignPlace place)
    {
        LeaveCampaign();
        CustomCampaign campaign = _campaignStore.Find(place.Campaign);
        if (campaign == null)
        {
            ShowMyCampaigns();
            return;
        }
        _showCurrent = () => ShowCampaignEditor(place);
        ShowOnly(_campaignEditor);
        _campaignEditor.Refresh(campaign, place);
    }

    private void LeaveBossEditor()
    {
        if (_place != null)
            ShowCampaignEditor(_place);
        else
            ShowMyBosses();
    }

    private void LeaveCardEditor()
    {
        if (_place != null)
            ShowCampaignEditor(_place);
        else
            ShowMyCards();
    }

    private void ShowCampaignSignIn(SignInResult result)
    {
        ShowMyCampaigns();
        if (!result.IsSignedIn)
            _popup.ShowMessage(Texts.Get("Anmelden"), Texts.Get("Die Anmeldung hat nicht geklappt. Versucht es noch einmal."));
        else
            _myCampaigns.ContinueUpload(result.Note.Substring(CampaignUploadWindow.NotePrefix.Length));
    }
}
