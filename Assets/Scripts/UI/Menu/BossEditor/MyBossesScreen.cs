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

    public MyBossesScreen(VisualElement root, EditorSetup setup, EditorSheet sheet, Func<int> getRank, Action onBack, Action<CustomBoss> onEdit, Action<CustomBoss> onFight)
        : base(root, "my-bosses-screen")
    {
        _setup = setup;
        _sheet = sheet;
        _getRank = getRank;
        _onEdit = onEdit;
        _onFight = onFight;
        _hint = root.Q<Label>("my-bosses-hint");
        _list = root.Q("my-bosses-list");
        BindClick(root.Q<Button>("my-bosses-back-button"), onBack);
        BindClick(root.Q<Button>("new-boss-button"), OpenNew);
    }

    public void Refresh()
    {
        List<CustomBoss> bosses = _setup.Store.Bosses.ToList();
        _hint.text = bosses.Count == 0 ? Texts.Get("Hier entstehen eure eigenen Bosse. Sie bleiben auf diesem Gerät gespeichert.") : Texts.Get("Tippt auf einen Boss, um ihn zu bearbeiten.");
        if (_setup.Store.Unreadable > 0)
            _hint.text += Texts.Format($" {_setup.Store.Unreadable} gespeicherte Bosse kann diese Version nicht lesen.");
        _list.Clear();
        foreach (CustomBoss boss in bosses)
            _list.Add(CreateCard(boss));
    }

    private VisualElement CreateCard(CustomBoss boss)
    {
        VisualElement entry = EditorParts.Box("my-boss");
        var card = new BannerCard(string.IsNullOrWhiteSpace(boss.Data.bossName) ? Texts.Get("Ohne Namen") : boss.Data.bossName, _setup.Pictures.GetBanner(boss), () => _onEdit(boss)) { name = "my-boss-card" };
        entry.Add(card.WithStar(boss.Data.rank));
        VisualElement buttons = EditorParts.Box("my-boss-buttons", entry);
        EditorParts.Button(buttons, Texts.Get("Kämpfen"), "ed-button", () => Fight(boss), "my-boss-fight");
        EditorParts.Button(buttons, Texts.Get("Kopieren"), "ed-button", () =>
        {
            _setup.Store.Copy(boss);
            Refresh();
        }, "my-boss-copy");
        EditorParts.Button(buttons, Texts.Get("Löschen"), "ed-button", () => _sheet.Ask(Texts.Get("Boss löschen?"), Texts.Format($"„{boss.Data.bossName}“ ist danach für immer weg."), Texts.Get("Löschen"), () =>
        {
            _setup.Store.Delete(boss);
            Refresh();
        }), "my-boss-delete").AddToClassList("ed-button--danger");
        return entry;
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

    // Takes some seconds, during which the menu stays alive. Closing the window stops it.
    private void Invent(VisualElement content, Label progress, int rank)
    {
        BossData boss = BossGenerator.Create(new SystemRandom(), rank);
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
            _onEdit(_setup.Store.Add(boss));
        }).Every(0);
    }
}
