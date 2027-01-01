using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// Chooses the picture of a page or of the whole campaign: a place and a figure, or an uploaded one.
public sealed class StoryPictureEditor
{
    private readonly CampaignTools _tools;

    public StoryPictureEditor(CampaignTools tools) => _tools = tools;

    public void Add(VisualElement parent, StoryPicture picture, CampaignStage stage)
    {
        var upload = new PictureEditor(_tools.Draft, _tools.Sheet, _tools.Content.GetOriginal, _tools.Refresh);
        VisualElement buttons = upload.Add(parent, new PictureSlot
        {
            Picture = picture.IsUploaded ? picture.upload : null,
            Hint = string.Empty,
            Frames = new[] { (picture.upload.upright, BossPictures.Upright, Texts.Get("Hochkant")), (picture.upload.wide, BossPictures.Wide, Texts.Get("Breit")) },
            OnUploaded = bytes => picture.upload = new BossPicture { file = _tools.Draft.AddPicture(bytes) },
            OnRemoved = () => picture.upload = new BossPicture()
        });
        if (picture.IsUploaded)
            return;
        EditorParts.Button(buttons, Texts.Format($"Figur: {DescribeFigure(picture.figure)}"), "ed-button", () => PickFigure(picture, stage), "pick-figure-button").SendToBack();
        EditorParts.Button(buttons, Texts.Format($"Ort: {DescribeScene(picture.scene)}"), "ed-button", () => PickScene(picture), "pick-scene-button").SendToBack();
    }

    private string DescribeScene(string scene)
    {
        if (scene == StoryPicture.StageBoss)
            return Texts.Get("Beim Monster");
        string name = MonsterLook.GetSceneName(scene);
        return name.Length > 0 ? name : Texts.Get("Unbekannt");
    }

    private string DescribeFigure(string figure) => figure.Length == 0 ? Texts.Get("Niemand") : figure == StoryPicture.StageBoss ? Texts.Get("Das Monster") : _tools.Content.FindBoss(figure)?.bossName ?? Texts.Get("Gelöscht");

    private void PickScene(StoryPicture picture)
    {
        var choices = new List<EditorChoice>
        {
            new EditorChoice { Text = Texts.Get("Beim Monster"), Detail = Texts.Get("Der Ort ändert sich mit dem Monster."), Art = "art-skull", IsChosen = picture.scene == StoryPicture.StageBoss, OnChosen = () => _tools.Change(() => picture.scene = StoryPicture.StageBoss) }
        };
        choices.AddRange(MonsterLook.Scenes.Select(scene => new EditorChoice
        {
            Text = MonsterLook.GetSceneName(scene), Picture = _tools.Setup.StandardBosses.FirstOrDefault(boss => boss.name == scene)?.bannerBackdrop, IsChosen = picture.scene == scene,
            OnChosen = () => _tools.Change(() => picture.scene = scene)
        }));
        _tools.Sheet.Pick(Texts.Get("Wo ist das?"), choices);
    }

    private void PickFigure(StoryPicture picture, CampaignStage stage)
    {
        EditorChoice Create(string name, string text, string group = null, UnityEngine.Texture2D banner = null, string art = "art-skull", string detail = null) => new EditorChoice
        {
            Text = text, Detail = detail, Group = group, Picture = banner, Art = art, IsChosen = picture.figure == name, OnChosen = () => _tools.Change(() => picture.figure = name)
        };
        var choices = new List<EditorChoice>
        {
            Create(string.Empty, Texts.Get("Niemand"), art: "art-icon-close"),
            Create(StoryPicture.StageBoss, Texts.Get("Das Monster"), detail: stage != null ? Texts.Get("Gegen das gekämpft wird") : Texts.Get("Aus der letzten Etappe"))
        };
        choices.AddRange(_tools.Setup.Bosses.Bosses.Select(boss => Create(boss.Data.name, boss.Data.bossName, Texts.Get("Meine Bosse"), _tools.Setup.BossPictures.GetBanner(boss))));
        choices.AddRange(_tools.Setup.StandardBosses.Select(boss => Create(boss.name, boss.bossName, Texts.Get("Bosse des Spiels"), boss.banner)));
        _tools.Sheet.Pick(Texts.Get("Wer ist zu sehen?"), choices);
    }
}
