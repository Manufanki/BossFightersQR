using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The bosses the players made, and the ways to a new one.
public sealed class MyBossesScreen : MenuScreen
{
    private const float SecondsPerFrame = 0.02f;
    private const float RandomGoal = 0.5f;

    private readonly EditorSetup _setup;
    private readonly EditorSheet _sheet;
    private readonly Action<CustomBoss> _onEdit;
    private readonly Action<CustomBoss> _onFight;
    private readonly Func<int> _getRank;
    private readonly Label _hint;
    private readonly VisualElement _list;
    private readonly ICommunityService _service;
    private readonly UploadWindow _upload;
    private readonly Label _account;
    private readonly Button _accountButton;
    // What this person has uploaded, as soon as the server has answered.
    private List<CommunityEntry> _online = new List<CommunityEntry>();
    private readonly CommunityBanners _onlinePictures;
    private bool _isShown;

    public MyBossesScreen(VisualElement root, EditorSetup setup, EditorSheet sheet, ICommunityService service, Func<int> getRank, Action onBack, Action<CustomBoss> onEdit, Action<CustomBoss> onFight)
        : base(root, "my-bosses-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _service = service;
        _onlinePictures = new CommunityBanners(setup.Pictures, name => setup.Templates.FirstOrDefault(boss => boss.name == name));
        Bind(() => { }, _onlinePictures.Clear);
        _upload = new UploadWindow(service, setup, sheet, () =>
        {
            if (_isShown)
                Refresh();
        });
        _getRank = getRank;
        _onEdit = onEdit;
        _onFight = onFight;
        _hint = root.Q<Label>("my-bosses-hint");
        _list = root.Q("my-bosses-list");
        _account = root.Q<Label>("account-text");
        _accountButton = root.Q<Button>("account-button");
        BindClick(_accountButton, ChangeAccount);
        BindClick(root.Q<Button>("my-bosses-back-button"), onBack);
        BindClick(root.Q<Button>("new-boss-button"), OpenNew);
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        _isShown = isActive;
        if (!isActive)
            _onlinePictures.Clear();
    }

    public void Refresh()
    {
        ShowList();
        if (!_service.IsSignedIn)
            return;
        _service.List(string.Empty, true, 0, reply =>
        {
            // Without an answer the list shows what this device remembers.
            if (!_isShown || reply.error.Length > 0 || !_service.IsSignedIn)
                return;
            UploadDialog.RememberName(reply.author);
            _online = reply.bosses;
            ShowList();
        });
    }

    // After signing in the players go on with the boss they wanted to upload.
    public void ContinueUpload(string bossId)
    {
        if (_setup.Store.Find(bossId) is CustomBoss boss)
            _upload.Open(boss);
    }

    private void ChangeAccount()
    {
        if (!_service.IsSignedIn)
        {
            _upload.AskToSignIn();
            return;
        }
        _service.SignOut();
        _online.Clear();
        ShowList();
    }

    private void ShowList()
    {
        List<CustomBoss> bosses = _setup.Store.Bosses.ToList();
        _hint.text = bosses.Count == 0 && _online.Count == 0 ? Texts.Get("Hier entstehen eure eigenen Bosse. Sie bleiben auf diesem Gerät, bis ihr sie hochladet.") : Texts.Get("Tippt auf einen Boss, um ihn zu bearbeiten.");
        if (_setup.Store.Unreadable > 0)
            _hint.text += Texts.Format($" {_setup.Store.Unreadable} gespeicherte Bosse kann diese Version nicht lesen.");
        _account.text = _service.IsSignedIn ? Texts.Get("Angemeldet") : Texts.Get("Zum Hochladen anmelden");
        _accountButton.text = _service.IsSignedIn ? Texts.Get("Abmelden") : Texts.Get("Anmelden");
        _list.Clear();
        foreach (CustomBoss boss in bosses)
            _list.Add(CreateCard(boss));
        foreach (CommunityEntry entry in _online.Where(entry => _setup.Store.Find(entry.LocalId) == null))
            _list.Add(CreateOnlineCard(entry));
    }

    // A boss from another device of this person.
    private VisualElement CreateOnlineCard(CommunityEntry entry)
    {
        VisualElement box = EditorParts.Box("my-boss");
        var card = new BannerCard(entry.name, _onlinePictures.GetBanner(entry), () => Fetch(entry)) { name = "online-boss-card" };
        box.Add(card.WithStar(entry.rank));
        EditorParts.Text(box, "my-boss-state", Texts.Get("Nur online. Antippen holt ihn auf dieses Gerät."));
        EditorParts.Button(EditorParts.Box("my-boss-buttons", box), Texts.Get("Offline nehmen"), "ed-button", () => _upload.AskToRemove(entry), "my-boss-remove").AddToClassList("ed-button--danger");
        return box;
    }

    private void Fetch(CommunityEntry entry)
    {
        _hint.text = Texts.Format($"„{entry.name}“ wird geladen …");
        BossLoader.Load(_service, entry, (loaded, error) =>
        {
            if (!_isShown)
                return;
            if (loaded != null && _setup.Store.Find(entry.LocalId) == null)
                _setup.Store.Add(loaded.Boss, loaded.ReadPicture, entry.LocalId);
            ShowList();
            if (loaded == null)
                _sheet.Message(Texts.Get("Das ging nicht"), CommunityErrors.Describe(error));
        });
    }

    private VisualElement CreateCard(CustomBoss boss)
    {
        VisualElement entry = EditorParts.Box("my-boss");
        var card = new BannerCard(string.IsNullOrWhiteSpace(boss.Data.bossName) ? Texts.Get("Ohne Namen") : boss.Data.bossName, _setup.Pictures.GetBanner(boss), () => _onEdit(boss)) { name = "my-boss-card" };
        entry.Add(card.WithStar(boss.Data.rank));
        CommunityEntry online = _online.Find(other => other.LocalId == boss.Id);
        bool isOnline = boss.Online.changed.Length > 0 || online != null;
        bool isNew = boss.Online.changed != boss.Changed;
        EditorParts.Text(entry, "my-boss-state", !isOnline ? Texts.Get("Nur auf diesem Gerät") : isNew ? Texts.Get("Online, aber noch ohne die letzten Änderungen") : Texts.Get("Online"));
        VisualElement buttons = EditorParts.Box("my-boss-buttons", entry);
        EditorParts.Button(buttons, Texts.Get("Kämpfen"), "ed-button", () => Fight(boss), "my-boss-fight");
        if (!isOnline || isNew)
            EditorParts.Button(buttons, isOnline ? Texts.Get("Aktualisieren") : Texts.Get("Hochladen"), "ed-button", () => _upload.Open(boss), "my-boss-upload");
        else if (online != null)
            EditorParts.Button(buttons, Texts.Get("Offline nehmen"), "ed-button", () => _upload.AskToRemove(online), "my-boss-remove");
        EditorParts.Button(buttons, Texts.Get("Kopieren"), "ed-button", () =>
        {
            _setup.Store.Copy(boss);
            Refresh();
        }, "my-boss-copy");
        EditorParts.Button(buttons, Texts.Get("Löschen"), "ed-button", () => _sheet.Ask(Texts.Get("Boss löschen?"), (isOnline ? Texts.Format($"„{boss.Data.bossName}“ verschwindet von diesem Gerät, bleibt aber online.") : Texts.Format($"„{boss.Data.bossName}“ ist danach für immer weg.")) + DescribeUse(_setup.FindCampaigns(boss.Data.name)), Texts.Get("Löschen"), () =>
        {
            _setup.Store.Delete(boss);
            Refresh();
        }), "my-boss-delete").AddToClassList("ed-button--danger");
        return entry;
    }

    // Empty if no campaign misses it.
    public static string DescribeUse(IEnumerable<CustomCampaign> campaigns)
    {
        string[] titles = campaigns.Select(campaign => $"„{campaign.Plan.title}“").ToArray();
        return titles.Length == 0 ? string.Empty : Texts.Format($"\n\nDiese Kampagnen brauchen danach einen Ersatz: {string.Join(", ", titles)}");
    }

    private void Fight(CustomBoss boss)
    {
        List<BossProblem> problems = BossCheck.Run(boss.Data);
        if (problems.Count > 0)
        {
            _sheet.Message(Texts.Get("Noch nicht bereit"), string.Join("\n", problems.Select(problem => problem.Text)));
            return;
        }
        _setup.Pictures.Apply(boss);
        _onFight(boss);
    }

    private void OpenNew() => _sheet.Pick(Texts.Get("Neuer Boss"), new List<EditorChoice>
    {
        new EditorChoice { Text = Texts.Get("Leer anfangen"), Detail = Texts.Get("50 Leben und ein einfacher Angriff. Alles andere baust du selbst."), Art = "art-effect-special", OnChosen = () => _onEdit(_setup.Store.Add(CreateEmpty())) },
        new EditorChoice { Text = Texts.Get("Boss als Vorlage"), Detail = Texts.Get("Eine Kopie eines bisherigen Bosses, die du umbauen kannst."), Art = "art-icon-copy", OnChosen = OpenTemplates },
        new EditorChoice { Text = Texts.Get("Zufälliger Boss"), Detail = Texts.Get("Das Spiel denkt sich einen Boss aus und stellt seine Leben mit Probekämpfen ein."), Art = "art-effect-repeat", OnChosen = OpenRandom }
    });

    public static BossData CreateEmpty()
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.bossName = Texts.Get("Neuer Boss");
        boss.rank = 1;
        boss.healthForHeroes = 2;
        boss.attacks.Add(new BossAttack { name = Texts.Get("Hieb"), minDamage = 2, maxDamage = 4 });
        return boss;
    }

    private void OpenTemplates()
    {
        IEnumerable<EditorChoice> own = _setup.Store.Bosses.Select(boss => new EditorChoice
        {
            Text = boss.Data.bossName, Detail = Describe(boss.Data), Group = Texts.Get("Meine Bosse"), Art = "art-boss-editor", Picture = _setup.Pictures.GetBanner(boss), OnChosen = () => _onEdit(_setup.Store.Copy(boss))
        });
        IEnumerable<EditorChoice> standard = _setup.Templates.Select(boss => new EditorChoice
        {
            Text = boss.bossName, Detail = Describe(boss), Group = Texts.Get("Bosse des Spiels"), Art = "art-skull", Picture = boss.banner,
            OnChosen = () =>
            {
                BossData copy = BossFormat.Read(BossFormat.Write(boss));
                copy.bossName = Texts.Format($"{boss.bossName} (Kopie)");
                _onEdit(_setup.Store.Add(copy, new[] { new BossPicture { template = boss.name } }));
            }
        });
        _sheet.Pick(Texts.Get("Welcher Boss?"), standard.Concat(own).ToList());
    }

    private static string Describe(BossData boss) =>
        Texts.Format($"Rang {boss.rank}, {boss.maxHP} Leben, {(boss.modularTriggers.Count == 1 ? Texts.Get("1 Reaktion") : Texts.Format($"{boss.modularTriggers.Count} Reaktionen"))}");

    private void OpenRandom()
    {
        int rank = Mathf.Clamp(_getRank() + 1, 1, HeroGroup.MaxRank);
        _sheet.Open(Texts.Get("Zufälliger Boss"), content =>
        {
            EditorParts.Number(content, Texts.Get("Rang des Bosses"), rank, 1, HeroGroup.MaxRank, true, chosen => rank = (int)chosen);
            EditorParts.Text(content, "ed-hint", Texts.Get("Je höher der Rang, desto stärker der Boss. Zwei Helden mit einem Rang darunter gewinnen etwa jeden zweiten Kampf."));
            Label progress = EditorParts.Text(content, "ed-hint", string.Empty);
            Button start = null;
            start = EditorParts.Button(content, Texts.Get("Boss erfinden"), "ed-wide-button", () =>
            {
                start.SetEnabled(false);
                Invent(content, progress, rank);
            }, "invent-boss-button");
        });
    }

    // A monster that fits the boss, and another look for its other state.
    public static List<BossPicture> CreatePictures(BossData boss, BossIdea idea)
    {
        MonsterLook look = MonsterMaker.Create(new SystemRandom(), idea);
        var pictures = new List<BossPicture> { new BossPicture { monster = look.Write() } };
        pictures.AddRange(boss.forms.Select(form => new BossPicture { form = form.name, monster = MonsterMaker.Change(look, form).Write() }));
        return pictures;
    }

    // Takes some seconds, during which the menu stays alive. Closing the window stops it.
    private void Invent(VisualElement content, Label progress, int rank)
    {
        BossData boss = BossGenerator.Create(new SystemRandom(), rank, out BossIdea idea);
        var balancer = new BossBalancer(_setup.GetCards(), new AnalysisSetup { Boss = boss }, rank - 1, RandomGoal);
        IVisualElementScheduledItem work = null;
        work = progress.schedule.Execute(() =>
        {
            if (progress.panel == null)
            {
                work.Pause();
                return;
            }
            balancer.Run(SecondsPerFrame);
            progress.text = Texts.Format($"{boss.bossName} übt noch: {balancer.Progress * 100:F0} %");
            if (!balancer.IsComplete)
                return;
            work.Pause();
            boss.maxHP = balancer.Health;
            _sheet.Close();
            _onEdit(_setup.Store.Add(boss, CreatePictures(boss, idea)));
        }).Every(0);
    }
}
