using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The campaigns the players made, and the ways to a new one.
public sealed class MyCampaignsScreen : MenuScreen
{
    private const float SecondsPerFrame = 0.02f;
    private const int MostRandomStages = 10;

    private readonly CampaignEditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Action<CustomCampaign> _onEdit;
    private readonly Label _hint;
    private readonly VisualElement _list;
    private readonly Label _account;
    private readonly Button _accountButton;
    private readonly CampaignUploadWindow _upload;
    private readonly CampaignCovers _covers;
    // What this person has uploaded, as soon as the server has answered.
    private List<CampaignEntry> _online = new List<CampaignEntry>();
    private bool _isShown;

    public MyCampaignsScreen(VisualElement root, CampaignEditorSetup setup, EditorSheet sheet, Action onBack, Action<CustomCampaign> onEdit) : base(root, "my-campaigns-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _onEdit = onEdit;
        _hint = root.Q<Label>("my-campaigns-hint");
        _list = root.Q("my-campaigns-list");
        _account = root.Q<Label>("campaigns-account-text");
        _accountButton = root.Q<Button>("campaigns-account-button");
        _covers = new CampaignCovers(setup.Service, name => setup.StandardBosses.FirstOrDefault(boss => boss.name == name));
        _upload = new CampaignUploadWindow(setup, sheet, () =>
        {
            if (_isShown)
                Refresh();
        });
        BindClick(root.Q<Button>("my-campaigns-back-button"), onBack);
        BindClick(root.Q<Button>("new-campaign-button"), OpenNew);
        BindClick(_accountButton, ChangeAccount);
        Bind(() => { }, _covers.Clear);
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        _isShown = isActive;
        if (!isActive)
        {
            _list.Clear();
            _covers.Clear();
        }
    }

    public void Refresh()
    {
        ShowList();
        if (!_setup.Service.IsSignedIn)
            return;
        _setup.Service.ListCampaigns(string.Empty, true, 0, reply =>
        {
            // Without an answer the list shows what this device remembers.
            if (!_isShown || reply.error.Length > 0 || !_setup.Service.IsSignedIn)
                return;
            UploadDialog.RememberName(reply.author);
            _online = reply.campaigns;
            ShowList();
        });
    }

    // After signing in the players go on with the campaign they wanted to upload.
    public void ContinueUpload(string id)
    {
        if (_setup.Store.Find(id) is CustomCampaign campaign)
            _upload.Open(campaign);
    }

    private void ChangeAccount()
    {
        if (!_setup.Service.IsSignedIn)
        {
            _upload.AskToSignIn();
            return;
        }
        _setup.Service.SignOut();
        _online.Clear();
        ShowList();
    }

    private void ShowList()
    {
        List<CustomCampaign> campaigns = _setup.Store.Campaigns.ToList();
        _hint.text = campaigns.Count == 0 && _online.Count == 0 ? Texts.Get("Hier entstehen eure eigenen Kampagnen. Sie bleiben auf diesem Gerät, bis ihr sie hochladet.") : Texts.Get("Tippt auf eine Kampagne, um sie zu bearbeiten.");
        if (_setup.Store.Unreadable > 0)
            _hint.text += Texts.Format($" {_setup.Store.Unreadable} gespeicherte Kampagnen kann diese Version nicht lesen.");
        _account.text = _setup.Service.IsSignedIn ? Texts.Get("Angemeldet") : Texts.Get("Zum Hochladen anmelden");
        _accountButton.text = _setup.Service.IsSignedIn ? Texts.Get("Abmelden") : Texts.Get("Anmelden");
        _list.Clear();
        _covers.Clear();
        foreach (CustomCampaign campaign in campaigns)
            _list.Add(CreateCard(campaign));
        foreach (CampaignEntry entry in _online.Where(entry => _setup.Store.Find(entry.LocalId) == null))
            _list.Add(CreateOnlineCard(entry));
    }

    public static string DescribeStages(int count) => count == 1 ? Texts.Get("1 Etappe") : Texts.Format($"{count} Etappen");

    private VisualElement CreateCard(CustomCampaign campaign)
    {
        CampaignContent content = _setup.Open(campaign);
        string title = string.IsNullOrWhiteSpace(campaign.Plan.title) ? Texts.Get("Ohne Namen") : campaign.Plan.title;
        VisualElement entry = EditorParts.Box("my-boss");
        BannerCard card = CampaignBanner.Create(title, content.GetImage(campaign.Plan.cover, null, true), () => _onEdit(campaign));
        card.name = "my-campaign-card";
        entry.Add(card);

        CampaignEntry online = _online.Find(other => other.LocalId == campaign.Id);
        bool isOnline = campaign.Online.changed.Length > 0 || online != null;
        bool isNew = campaign.Online.changed != campaign.Changed;
        int own = content.GetOwnCards().Count;
        string state = DescribeStages(campaign.Plan.stages.Count) + (own == 0 ? string.Empty : own == 1 ? Texts.Get(", 1 eigene Karte") : Texts.Format($", {own} eigene Karten"));
        EditorParts.Text(entry, "my-boss-state", !isOnline ? state : $"{state}. {(isNew ? Texts.Get("Online, aber noch ohne die letzten Änderungen") : Texts.Get("Online"))}");
        VisualElement buttons = EditorParts.Box("my-boss-buttons", entry);
        buttons.AddToClassList("my-campaign-buttons");
        EditorParts.Button(buttons, Texts.Get("Spielen"), "ed-button", () => Play(campaign, content), "my-campaign-play").AddToClassList("ed-button--go");
        EditorParts.Button(buttons, Texts.Get("Bearbeiten"), "ed-button", () => _onEdit(campaign), "my-campaign-edit");
        if (!isOnline || isNew)
            EditorParts.Button(buttons, isOnline ? Texts.Get("Aktualisieren") : Texts.Get("Hochladen"), "ed-button", () => _upload.Open(campaign), "my-campaign-upload");
        else if (online != null)
            EditorParts.Button(buttons, Texts.Get("Offline nehmen"), "ed-button", () => _upload.AskToRemove(online), "my-campaign-remove");
        if (own > 0)
            AddPrintButton(buttons, onDone => _setup.Print(content, _sheet, onDone), "my-campaign-print");
        EditorParts.Button(buttons, Texts.Get("Kopieren"), "ed-button", () =>
        {
            _setup.Store.Copy(campaign);
            Refresh();
        }, "my-campaign-copy");
        EditorParts.Button(buttons, Texts.Get("Löschen"), "ed-button", () => _sheet.Ask(Texts.Get("Kampagne löschen?"), (isOnline ? Texts.Format($"„{title}“ verschwindet von diesem Gerät, bleibt aber online.") : Texts.Format($"„{title}“ ist danach für immer weg.")) + " " + Texts.Get("Monster und eigene Karten bleiben in der Werkstatt."), Texts.Get("Löschen"), () =>
        {
            _setup.Store.Delete(campaign);
            Refresh();
        }), "my-campaign-delete").AddToClassList("ed-button--danger");
        return entry;
    }

    // Nobody can press it again before it is done.
    public static void AddPrintButton(VisualElement parent, Action<Action> print, string name)
    {
        Button button = null;
        button = EditorParts.Button(parent, Texts.Get("Karten als PDF"), "ed-button", () =>
        {
            button.SetEnabled(false);
            print(() => button.SetEnabled(true));
        }, name);
    }

    // A campaign from another device of this person.
    private VisualElement CreateOnlineCard(CampaignEntry entry)
    {
        VisualElement box = EditorParts.Box("my-boss");
        BannerCard card = _covers.Create(entry, () => Fetch(entry));
        card.name = "online-campaign-card";
        box.Add(card);
        EditorParts.Text(box, "my-boss-state", Texts.Get("Nur online. Antippen holt sie auf dieses Gerät."));
        EditorParts.Button(EditorParts.Box("my-boss-buttons", box), Texts.Get("Offline nehmen"), "ed-button", () => _upload.AskToRemove(entry), "my-campaign-remove").AddToClassList("ed-button--danger");
        return box;
    }

    private void Fetch(CampaignEntry entry)
    {
        _hint.text = Texts.Format($"„{entry.name}“ wird geladen …");
        CampaignLoader.Load(_setup.Service, entry.id, name => _setup.StandardBosses.FirstOrDefault(boss => boss.name == name), _setup.GameCards, (content, error) =>
        {
            if (!_isShown)
                return;
            if (content != null && _setup.Store.Find(entry.LocalId) == null)
                _setup.Store.Import(content, _setup.Bosses, _setup.Cards, entry.LocalId);
            content?.DisposePictures();
            ShowList();
            if (content == null)
                _sheet.Message(Texts.Get("Das ging nicht"), CampaignErrors.Describe(error));
        });
    }

    private void Play(CustomCampaign campaign, CampaignContent content)
    {
        List<CampaignProblem> problems = CampaignCheck.Run(content).Where(problem => !problem.IsHint).ToList();
        if (problems.Count > 0)
            _sheet.Message(Texts.Get("Noch nicht bereit"), string.Join("\n", problems.Select(problem => problem.Stage >= 0 ? Texts.Format($"Etappe {problem.Stage + 1}: {problem.Text}") : problem.Text)));
        else
            _setup.OnPlay(campaign);
    }

    private void OpenNew() => _sheet.Pick(Texts.Get("Neue Kampagne"), new List<EditorChoice>
    {
        new EditorChoice { Text = Texts.Get("Leer anfangen"), Detail = Texts.Get("Eine Etappe ohne Monster. Alles andere baust du selbst."), Art = "art-effect-special", OnChosen = () => _onEdit(_setup.Store.Add(CreateEmpty())) },
        new EditorChoice { Text = Texts.Get("Kampagne als Vorlage"), Detail = Texts.Get("Eine Kopie einer bisherigen Kampagne zum Umbauen."), Art = "art-icon-copy", OnChosen = OpenTemplates },
        new EditorChoice { Text = Texts.Get("Zufällige Kampagne"), Detail = Texts.Get("Du wählst die Zahl der Etappen und den Rang am Ende. Monster und Beute kommen aus dem Zufall, die Story schreibst du."), Art = "art-effect-repeat", OnChosen = OpenRandom }
    });

    public static CampaignPlan CreateEmpty()
    {
        var plan = new CampaignPlan { title = Texts.Get("Neue Kampagne"), cover = new StoryPicture { figure = StoryPicture.StageBoss } };
        plan.stages.Add(CampaignStage.Create());
        return plan;
    }

    private void OpenTemplates()
    {
        IEnumerable<EditorChoice> own = _setup.Store.Campaigns.Select(campaign => new EditorChoice
        {
            Text = campaign.Plan.title, Detail = DescribeStages(campaign.Plan.stages.Count), Group = Texts.Get("Meine Kampagnen"), Art = "art-campaign-editor", OnChosen = () => _onEdit(_setup.Store.Copy(campaign))
        });
        IEnumerable<EditorChoice> standard = _setup.StandardCampaigns.Where(campaign => GetBosses(campaign).Count > 0).Select(campaign => new EditorChoice
        {
            Text = campaign.title, Detail = DescribeStages(GetBosses(campaign).Count), Group = Texts.Get("Kampagnen des Spiels"), Art = "art-campaign-editor", Picture = campaign.banner, OnChosen = () => _onEdit(_setup.Store.Add(CreateFrom(campaign, _setup.GameCards)))
        });
        _sheet.Pick(Texts.Get("Welche Kampagne?"), own.Concat(standard).ToList());
    }

    private static List<BossData> GetBosses(CampaignData campaign) => campaign.bosses.Select(entry => entry.boss).Where(boss => boss != null && boss.attacks.Count > 0).Take(CampaignPlan.MostStages).ToList();

    // Every boss becomes a stage with the usual loot of its rank.
    public static CampaignPlan CreateFrom(CampaignData campaign, IReadOnlyList<CardData> cards)
    {
        var plan = new CampaignPlan { title = Texts.Format($"{campaign.title} (Kopie)"), cover = new StoryPicture { figure = StoryPicture.StageBoss } };
        var used = new HashSet<string>();
        foreach (BossData boss in GetBosses(campaign))
        {
            CampaignStage stage = CampaignStage.Create();
            stage.title = boss.bossName;
            stage.boss = boss.name;
            stage.loot = HeroDeck.GetLoot(cards, Mathf.Clamp(boss.rank, 1, HeroGroup.MaxRank)).Select(card => card.name).Where(used.Add).ToList();
            plan.stages.Add(stage);
        }
        return plan;
    }

    private void OpenRandom()
    {
        int stages = 4;
        int rank = 4;
        _sheet.Open(Texts.Get("Zufällige Kampagne"), content =>
        {
            EditorParts.Number(content, Texts.Get("Etappen"), stages, 1, MostRandomStages, true, chosen => stages = (int)chosen);
            EditorParts.Number(content, Texts.Get("Rang am Ende"), rank, 1, HeroGroup.MaxRank, true, chosen => rank = (int)chosen);
            EditorParts.Text(content, "ed-hint", Texts.Get("Die Monster werden von Etappe zu Etappe stärker. Jede Truhe bekommt 4 Karten, eine davon ist neu erfunden."));
            Label progress = EditorParts.Text(content, "ed-hint", string.Empty);
            Button start = null;
            start = EditorParts.Button(content, Texts.Get("Kampagne erfinden"), "ed-wide-button", () =>
            {
                start.SetEnabled(false);
                Invent(progress, stages, rank);
            }, "invent-campaign-button");
        }, isQuestion: true);
    }

    // Takes some seconds, during which the menu stays alive. Closing the window stops it.
    private void Invent(Label progress, int stages, int rank)
    {
        var inventor = new CampaignInventor(_setup.GetSimulation(), _setup.GameCards, stages, rank);
        IVisualElementScheduledItem work = null;
        work = progress.schedule.Execute(() =>
        {
            if (progress.panel == null)
            {
                work.Pause();
                return;
            }
            inventor.Run(SecondsPerFrame);
            progress.text = Texts.Format($"Monster {inventor.Stage} von {stages} übt noch: {inventor.Progress * 100:F0} %");
            if (!inventor.IsComplete)
                return;
            work.Pause();
            CampaignPlan plan = inventor.Create(_setup.Bosses, _setup.Cards);
            _sheet.Close();
            _onEdit(_setup.Store.Add(plan));
        }).Every(0);
    }
}
