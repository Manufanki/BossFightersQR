using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The boss of a stage: how it looks, how strong it is, and the ways to another one.
public sealed class StageBossPage
{
    private const float SecondsPerFrame = 0.015f;

    private readonly CampaignTools _tools;

    public StageBossPage(CampaignTools tools) => _tools = tools;

    public void Build(VisualElement form)
    {
        CampaignStage stage = _tools.Stage;
        BossData boss = _tools.Content.FindBoss(stage);
        VisualElement panel = EditorParts.Panel(form, boss == null ? Texts.Get("Noch kein Monster") : null);
        if (boss != null)
            ShowBoss(panel, stage, boss);
        else if (stage.boss.Length > 0)
            EditorParts.Text(panel, "ed-problem", Texts.Get("Das Monster wurde gelöscht."));

        VisualElement other = EditorParts.Panel(form, boss == null ? Texts.Get("Monster wählen") : Texts.Get("Anderes Monster"));
        AddWay(other, Texts.Get("Zufallsmonster"), Texts.Get("Rang wählen, wie beim Schnellen Spiel"), "art-effect-repeat", Invent, "stage-random-boss");
        AddWay(other, Texts.Get("Neu bauen"), Texts.Get("Öffnet den Monster-Editor und kommt hierher zurück"), "art-effect-special", () => Edit(_tools.Setup.Bosses.Add(MyBossesScreen.CreateEmpty())), "stage-new-boss");
        int own = _tools.Setup.Bosses.Bosses.Count();
        if (own > 0)
            AddWay(other, Texts.Get("Aus „Meine Bosse“"), own == 1 ? Texts.Get("1 eigener Boss") : Texts.Format($"{own} eigene Bosse"), "art-boss-editor", PickOwn, "stage-own-boss");
        AddWay(other, Texts.Get("Aus „Alle Bosse“"), Texts.Get("Bosse des Spiels und Bosse anderer Spieler"), "art-community", PickAny, "stage-any-boss");
    }

    public static void AddWay(VisualElement parent, string title, string detail, string art, Action onTap, string name)
    {
        Button button = EditorParts.Button(parent, string.Empty, "ed-pick", onTap, name);
        EditorParts.Picture(button, "ed-pick-art", art).AddToClassList("ce-way-art");
        VisualElement text = EditorParts.Box("ed-pick-text", button);
        text.pickingMode = PickingMode.Ignore;
        EditorParts.Text(text, "ed-pick-name", title);
        EditorParts.Text(text, "ed-pick-detail", detail);
    }

    private void ShowBoss(VisualElement panel, CampaignStage stage, BossData boss)
    {
        VisualElement picture = EditorParts.Box("ce-picture", panel);
        picture.AddToClassList("ce-picture--boss");
        picture.Add(new StoryPictureView(new StoryImage { Scene = _tools.Content.GetBanner(stage) }));
        EditorParts.Text(picture, "banner-title", boss.bossName).enableRichText = false;
        picture.Add(new StarLabel(boss.rank, "banner-star"));

        VisualElement facts = EditorParts.Box("ce-facts", panel);
        AddFact(facts, "art-heart", Texts.Format($"{boss.maxHP} Leben"));
        if (boss.enrageRound > 0)
            AddFact(facts, "art-skull", Texts.Format($"Wut ab Runde {boss.enrageRound}"));
        List<BossProblem> problems = BossCheck.Run(boss);
        if (problems.Count == 0)
            ShowChance(EditorParts.Text(facts, "ce-chance", string.Empty), new StageAnalysis(_tools.Setup.GetSimulation(), _tools.Content, _tools.Place.Stage));
        foreach (BossProblem problem in problems)
            EditorParts.Text(panel, "ed-problem", problem.Text);

        VisualElement buttons = EditorParts.Box("ed-buttons", panel);
        CustomBoss own = _tools.Content.FindCustomBoss(stage.boss);
        if (own != null)
            EditorParts.Button(buttons, Texts.Get("Im Monster-Editor bearbeiten"), "ed-button", () => Edit(own), "stage-edit-boss");
        else
            EditorParts.Button(buttons, Texts.Get("Als Kopie bearbeiten"), "ed-button", () =>
            {
                BossData copy = BossFormat.Read(BossFormat.Write(boss));
                copy.bossName = Texts.Format($"{boss.bossName} (Kopie)");
                Edit(_tools.Setup.Bosses.Add(copy, new[] { new BossPicture { template = boss.name } }));
            }, "stage-copy-boss");
        if (problems.Count == 0)
            EditorParts.Button(buttons, Texts.Get("Probekampf"), "ed-button", () =>
            {
                CampaignPlace place = _tools.Remember();
                _tools.Draft.Settle();
                _tools.Setup.OnTrial(place, place.Stage);
            }, "stage-trial-button").AddToClassList("ed-button--go");
    }

    private static void AddFact(VisualElement parent, string art, string text)
    {
        EditorParts.Picture(parent, "ce-fact-art", art);
        EditorParts.Text(parent, "ce-fact", text);
    }

    // Practice fights with the rank and the loot of this stage, until the page is left.
    public static void ShowChance(Label label, StageAnalysis analysis, bool isShort = false)
    {
        label.text = Texts.Get("Die Helden üben …");
        IVisualElementScheduledItem work = null;
        work = label.schedule.Execute(() =>
        {
            analysis.Run(SecondsPerFrame);
            if (analysis.Fights >= StageAnalysis.FirstFights)
                label.text = isShort ? $"{analysis.WinRate * 100:F0} %" : Texts.Format($"Duo gewinnt {analysis.WinRate * 100:F0} %, {ChanceTable.GetNumber(analysis.AverageRounds)} Runden");
            if (analysis.IsComplete)
                work.Pause();
        }).Every(0);
    }

    private void Choose(string boss)
    {
        CampaignStage stage = _tools.Stage;
        BossData before = _tools.Content.FindBoss(stage);
        _tools.Change(() =>
        {
            stage.boss = boss;
            // A title nobody has thought about yet follows the boss.
            if (string.IsNullOrWhiteSpace(stage.title) || before != null && stage.title == before.bossName)
                stage.title = _tools.Content.FindBoss(stage)?.bossName ?? string.Empty;
        });
    }

    private void Edit(CustomBoss boss)
    {
        if (_tools.Stage.boss != boss.Data.name)
            Choose(boss.Data.name);
        CampaignPlace place = _tools.Remember();
        _tools.Draft.Settle();
        _tools.Setup.OnEditBoss(place, boss);
    }

    private void PickOwn() => _tools.Sheet.Pick(Texts.Get("Welcher Boss?"), _tools.Setup.Bosses.Bosses.Select(boss => new EditorChoice
    {
        Text = boss.Data.bossName, Detail = Describe(boss.Data), Art = "art-boss-editor", Picture = _tools.Setup.BossPictures.GetBanner(boss), IsChosen = boss.Data.name == _tools.Stage.boss, OnChosen = () => Choose(boss.Data.name)
    }).ToList());

    private static string Describe(BossData boss) => Texts.Format($"Rang {boss.rank}, {boss.maxHP} Leben");

    private void PickAny()
    {
        var choices = new List<EditorChoice> { new EditorChoice { Text = Texts.Get("Von anderen Spielern"), Detail = Texts.Get("Kommt als Kopie zu „Meine Bosse“"), Art = "art-community", OnChosen = () => PickOnline(string.Empty) } };
        choices.AddRange(_tools.Setup.StandardBosses.Select(boss => new EditorChoice
        {
            Text = boss.bossName, Detail = Describe(boss), Group = Texts.Get("Bosse des Spiels"), Picture = boss.banner, Art = "art-skull", IsChosen = boss.name == _tools.Stage.boss, OnChosen = () => Choose(boss.name)
        }));
        _tools.Sheet.Pick(Texts.Get("Welcher Boss?"), choices);
    }

    private void PickOnline(string search) => _tools.Sheet.Open(Texts.Get("Von anderen Spielern"), content =>
    {
        TextField input = EditorParts.Input(content, search, false, _ => { });
        input.textEdition.placeholder = Texts.Get("Boss oder Name suchen");
        input.isDelayed = true;
        Label state = EditorParts.Text(content, "ed-hint", string.Empty);
        VisualElement list = EditorParts.Box("ed-choices", content);
        int question = 0;
        bool isLoading = false;
        void Load()
        {
            int asked = ++question;
            state.text = Texts.Get("Bosse werden geladen …");
            list.Clear();
            _tools.Setup.Service.List(search.Trim(), false, 0, reply =>
            {
                if (asked != question || list.panel == null)
                    return;
                state.text = reply.error.Length > 0 ? CommunityErrors.Describe(reply.error) : reply.bosses.Count == 0 ? Texts.Get("Dazu gibt es keinen Boss.") : string.Empty;
                foreach (CommunityEntry entry in reply.bosses)
                    AddWay(list, entry.name, Texts.Format($"Rang {entry.rank}, {entry.health} Leben, von {entry.author}"), "art-community", () => Fetch(entry), "online-boss");
            });
        }
        void Fetch(CommunityEntry entry)
        {
            if (isLoading)
                return;
            isLoading = true;
            state.text = Texts.Format($"„{entry.name}“ wird geladen …");
            BossLoader.Load(_tools.Setup.Service, entry, (loaded, error) =>
            {
                isLoading = false;
                if (list.panel == null)
                    return;
                if (loaded == null)
                {
                    state.text = CommunityErrors.Describe(error);
                    return;
                }
                CustomBoss copy = _tools.Setup.Bosses.Add(loaded.Boss, loaded.ReadPicture);
                _tools.Sheet.Close();
                Choose(copy.Data.name);
            });
        }
        input.RegisterValueChangedCallback(change =>
        {
            search = change.newValue;
            Load();
        });
        Load();
    }, isQuestion: true);

    private void Invent()
    {
        int rank = Mathf.Clamp(_tools.Content.GetRank(_tools.Place.Stage) + 1, 1, HeroGroup.MaxRank);
        _tools.Sheet.Open(Texts.Get("Zufallsmonster"), content =>
        {
            EditorParts.Number(content, Texts.Get("Rang"), rank, 1, HeroGroup.MaxRank, true, chosen => rank = (int)chosen);
            EditorParts.Text(content, "ed-hint", Texts.Format($"An dieser Stelle haben die Helden Rang {_tools.Content.GetRank(_tools.Place.Stage)}. Ein Rang darüber ist fordernd."));
            Label progress = EditorParts.Text(content, "ed-hint", string.Empty);
            Button start = null;
            start = EditorParts.Button(content, Texts.Get("Boss erfinden"), "ed-wide-button", () =>
            {
                start.SetEnabled(false);
                var invention = new BossInvention(_tools.Setup.GetSimulation(), rank);
                IVisualElementScheduledItem work = null;
                work = progress.schedule.Execute(() =>
                {
                    if (progress.panel == null)
                    {
                        work.Pause();
                        return;
                    }
                    invention.Run(SecondsPerFrame);
                    progress.text = Texts.Format($"{invention.Boss.bossName} übt noch: {invention.Progress * 100:F0} %");
                    if (!invention.IsComplete)
                        return;
                    work.Pause();
                    _tools.Sheet.Close();
                    Choose(_tools.Setup.Bosses.Add(invention.Boss, invention.Pictures).Data.name);
                }).Every(0);
            }, "stage-invent-button");
        }, isQuestion: true);
    }
}
