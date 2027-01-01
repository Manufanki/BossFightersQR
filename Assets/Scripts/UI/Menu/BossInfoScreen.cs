using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// Everything about one boss before the fight. Choosing a difficulty changes the shown health.
public sealed class BossInfoScreen : MenuScreen
{
    private const string BumpClass = "stat-value--bump";

    private const int AnalysisChapter = 3;
    private const int NoChapter = -1;

    private readonly GroupStore _groups;
    private readonly BossAnalysisView _analysis;
    private readonly VisualElement _backdrop;
    private readonly Label _name;
    private readonly Label _victory;
    private readonly Label _rank;
    private readonly Label _health;
    private readonly VisualElement _enrage;
    private readonly Label _enrageRound;
    private readonly VisualElement _statusEffects;
    private readonly Label _difficultyName;
    private readonly Dictionary<Difficulty, Button> _difficultyButtons = new Dictionary<Difficulty, Button>();
    private readonly List<(Button ribbon, VisualElement panel, Label text)> _chapters = new List<(Button, VisualElement, Label)>();
    private readonly VisualElement _chapterList;

    private CampaignData _campaign;
    private BossData _boss;
    private Difficulty _difficulty = Difficulty.Advanced;
    private int _openChapter;

    public BossInfoScreen(VisualElement root, GroupStore groups, BossAnalysisView analysis, Action<CampaignData> onBack,
        Action<CampaignData, BossData, Difficulty> onStart) : base(root, "boss-info-screen")
    {
        _groups = groups;
        _analysis = analysis;
        _backdrop = root.Q("boss-info-backdrop");
        _name = root.Q<Label>("boss-info-name");
        _victory = root.Q<Label>("boss-info-victory");
        _rank = root.Q<Label>("boss-info-rank");
        _health = root.Q<Label>("boss-info-health");
        _enrage = root.Q("boss-info-enrage");
        _enrageRound = root.Q<Label>("boss-info-enrage-round");
        _statusEffects = root.Q("boss-info-status-effects");
        _difficultyName = root.Q<Label>("difficulty-name");
        _chapterList = Screen.Q(className: "chapters");

        foreach (string chapter in new[] { "legend", "tips", "abilities", "analysis" })
        {
            int index = _chapters.Count;
            _chapters.Add((root.Q<Button>($"{chapter}-ribbon"), root.Q($"{chapter}-panel"), root.Q<Label>($"{chapter}-text")));
            BindClick(_chapters[index].ribbon, () => OpenChapter(index));
        }
        foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
        {
            Difficulty choice = difficulty;
            _difficultyButtons[choice] = root.Q<Button>($"difficulty-{choice.ToString().ToLowerInvariant()}");
            BindClick(_difficultyButtons[choice], () => ChooseDifficulty(choice));
        }
        BindClick(root.Q<Button>("boss-info-back-button"), () => onBack(_campaign));
        BindClick(root.Q<Button>("start-fight-button"), () => onStart(_campaign, _boss, _difficulty));
    }

    // In a campaign of the players only the victories there count.
    public void Refresh(CampaignData campaign, BossData boss, CampaignRun run = null, int stage = 0)
    {
        _campaign = campaign;
        _boss = boss;
        _name.text = boss.bossName;
        // Nobody has seen a random monster before, so it stands there itself and no text covers it.
        bool isNew = QuickMonster.Is(boss);
        ShowBackdrop(_backdrop, !isNew ? boss.backdrop : UnityEngine.Screen.width > UnityEngine.Screen.height ? boss.banner : boss.fightPicture);
        _rank.text = boss.rank.ToString();
        _enrageRound.text = boss.enrageRound.ToString();
        SetVisible(_enrage, boss.enrageRound > 0);

        Difficulty? victory = run != null ? run.Progress.GetBestVictory(run.Plan.stages[stage]) : _groups.Active?.GetBestVictory(boss);
        _victory.text = victory.HasValue ? Texts.Format($"Besiegt: {HeroCatalog.GetName(victory.Value)}") : Texts.Get("Noch nicht besiegt");

        SetVisible(_victory, !isNew);

        _statusEffects.Clear();
        foreach (StatusEffectType type in boss.GetStatusEffects())
        {
            var icon = new VisualElement();
            icon.AddToClassList("status-icon");
            icon.AddToClassList(HeroCatalog.GetArtClass(type));
            _statusEffects.Add(icon);
        }

        string[] texts = { boss.legend, boss.tips, boss.abilities };
        for (int i = 0; i < texts.Length; i++)
        {
            _chapters[i].text.text = texts[i];
            SetVisible(_chapters[i].ribbon, !string.IsNullOrWhiteSpace(texts[i]));
        }
        // Bosses without an attack are not finished yet.
        SetVisible(_chapters[AnalysisChapter].ribbon, _analysis != null && boss.attacks.Count > 0);
        OpenChapter(isNew ? NoChapter : Math.Max(0, Array.FindIndex(texts, text => !string.IsNullOrWhiteSpace(text))));
        ShowDifficulty();
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            _analysis?.Stop();
    }

    private void OpenChapter(int index)
    {
        _openChapter = index;
        for (int i = 0; i < _chapters.Count; i++)
        {
            SetVisible(_chapters[i].panel, i == index && (i == AnalysisChapter || !string.IsNullOrWhiteSpace(_chapters[i].text.text)));
            _chapters[i].ribbon.EnableInClassList("ribbon--open", i == index);
        }
        _chapterList.EnableInClassList("chapters--closed", index == NoChapter);
        ShowAnalysis();
    }

    // Only runs while the players look at it.
    private void ShowAnalysis()
    {
        if (_openChapter == AnalysisChapter)
            _analysis.Show(_boss, _difficulty);
        else
            _analysis?.Stop();
    }

    private void ChooseDifficulty(Difficulty difficulty)
    {
        if (difficulty == _difficulty)
            return;

        _difficulty = difficulty;
        ShowDifficulty();
        ShowAnalysis();

        // A short jump draws the eye to the new value.
        _health.AddToClassList(BumpClass);
        _health.schedule.Execute(() => _health.RemoveFromClassList(BumpClass)).StartingIn(150);
    }

    private void ShowDifficulty()
    {
        _health.text = _boss.GetMaxHP(_difficulty).ToString();
        string group = _boss.healthForHeroes > 0 ? Texts.Format($", Leben für {_boss.healthForHeroes} Helden") : string.Empty;
        _difficultyName.text = HeroCatalog.GetName(_difficulty) + group;
        foreach (KeyValuePair<Difficulty, Button> entry in _difficultyButtons)
            entry.Value.EnableInClassList("difficulty-button--selected", entry.Key == _difficulty);
    }
}
