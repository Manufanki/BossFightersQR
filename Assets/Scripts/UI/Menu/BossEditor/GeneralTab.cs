using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Name, picture and texts, with the boss information of the menu as the preview.
public sealed class GeneralTab : EditorTab
{
    private readonly PictureEditor _picture;
    private VisualElement _backdrop;
    private Label _name;
    private Label _rank;
    private Label _health;
    private Label _enrage;
    private Label _text;
    private VisualElement _status;

    public override string Title => Texts.Get("Allgemein");
    public override string Name => "general";
    public override bool HasList => false;
    public override BossArea? Area => BossArea.General;

    public GeneralTab(EditorTools tools) : base(tools) => _picture = new PictureEditor(tools);

    public override void BuildForm(VisualElement form)
    {
        var target = new FieldTarget(Boss, Tools.Refresh);
        VisualElement basics = EditorParts.Panel(form, Texts.Get("Steckbrief"));
        EditorParts.Input(EditorParts.Row(basics, Texts.Get("Name")), Boss.bossName, false, text =>
        {
            Boss.bossName = text;
            Draft.Touch();
        }, 28).name = "boss-name-input";
        EditorParts.Number(basics, Texts.Get("Rang"), Boss.rank, 0, 20, true, rank =>
        {
            Boss.rank = (int)rank;
            Draft.Touch();
        });
        _picture.Add(EditorParts.Panel(form, Texts.Get("Bild")), string.Empty);

        AddText(EditorParts.Panel(form, Texts.Get("Legende"), Texts.Get("Die Geschichte des Bosses.")), Boss.legend, text => Boss.legend = text, "legend-input");
        AddText(EditorParts.Panel(form, Texts.Get("Tipps")), Boss.tips, text => Boss.tips = text, "tips-input");
        VisualElement abilities = EditorParts.Panel(form, Texts.Get("Bossfähigkeiten"), Texts.Get("Das lesen die Spieler vor dem Kampf."));
        AddText(abilities, Boss.abilities, text => Boss.abilities = text, "abilities-input");
        EditorParts.Button(abilities, Texts.Get("Aus den Reaktionen schreiben"), "ed-button", () =>
        {
            Boss.abilities = BossWords.DescribeAbilities(Boss);
            Draft.Touch();
            Tools.Refresh();
        }, "write-abilities-button");
    }

    private void AddText(VisualElement panel, string text, Action<string> set, string name) => EditorParts.Input(panel, text, true, changed =>
    {
        set(changed);
        Draft.Touch();
    }).name = name;

    public override void BuildPreview(VisualElement preview)
    {
        VisualElement card = EditorParts.Box("ed-info", preview);
        _backdrop = EditorParts.Box("backdrop", card);
        _name = EditorParts.Text(card, "ed-info-name", string.Empty);
        VisualElement stats = EditorParts.Box("info-stats", card);
        _rank = EditorParts.Text(stats, "star", string.Empty);
        _rank.AddToClassList("info-star");
        _health = AddStat(stats, "art-heart");
        _enrage = AddStat(stats, "art-skull");
        _status = EditorParts.Box("status-icons", stats);
        var scroll = new ScrollView { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
        scroll.AddToClassList("ed-info-text");
        _text = EditorParts.Text(scroll, "chapter-text", string.Empty);
        card.Add(scroll);
        RefreshPreview();
    }

    private static Label AddStat(VisualElement stats, string art)
    {
        VisualElement stat = EditorParts.Box("stat", stats);
        EditorParts.Box("stat-icon", stat).AddToClassList(art);
        return EditorParts.Text(stat, "stat-value", string.Empty);
    }

    public override void RefreshPreview()
    {
        if (_name == null)
            return;
        _backdrop.style.backgroundImage = Boss.backdrop != null ? new StyleBackground(Boss.backdrop) : new StyleBackground(StyleKeyword.Null);
        _name.text = Boss.bossName;
        _rank.text = Boss.rank.ToString();
        _health.text = Boss.maxHP.ToString();
        _enrage.text = Boss.enrageRound.ToString();
        _enrage.parent.style.display = Boss.enrageRound > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _status.Clear();
        foreach (StatusEffectType type in Boss.GetStatusEffects().Take(4))
            EditorParts.Box("status-icon", _status).AddToClassList(HeroCatalog.GetArtClass(type));
        _text.text = string.Join("\n\n", new[] { Boss.legend, Boss.tips, Boss.abilities }.Where(text => !string.IsNullOrWhiteSpace(text)));
    }
}
