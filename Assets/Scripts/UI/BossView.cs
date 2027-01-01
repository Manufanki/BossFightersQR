using UnityEngine;
using UnityEngine.UIElements;

// The boss behind everything else, with its name, health and poison tokens.
public sealed class BossView : HudView
{
    private readonly HitClock _hits;
    private readonly HealthBar _bar;
    private readonly VisualElement _barElement;
    private readonly Label _hpLabel;
    private readonly VisualElement _numbers;
    private int _shownHP;
    private readonly VisualElement _poison;
    private readonly Label _poisonLabel;
    private readonly VisualElement _picture;
    private readonly VisualElement _widePicture;

    public BossView(VisualElement root, GameSession session, HitClock hits) : base(session)
    {
        _hits = hits;
        BossController boss = session.Boss;
        _hpLabel = root.Q<Label>("hp-label");
        _barElement = root.Q("boss-health-bar");
        _bar = new HealthBar(_barElement);
        _numbers = root.Q("boss-numbers");
        _poison = root.Q("boss-poison");
        _poisonLabel = root.Q<Label>("poison-label");

        _picture = root.Q("fight-picture");
        // USS shows this one instead on wide screens.
        _widePicture = root.Q("fight-picture-wide");
        ShowPictures();
        Bind(() => boss.OnFormEntered += HandleFormEntered, () => boss.OnFormEntered -= HandleFormEntered);

        root.Q<Label>("boss-name").text = boss.BossName;
        Bind(() => boss.OnHPChanged += HandleHPChanged, () => boss.OnHPChanged -= HandleHPChanged);
        Bind(() => boss.OnPoisonTokensChanged += ShowPoison, () => boss.OnPoisonTokensChanged -= ShowPoison);
        Bind(() => boss.OnSecretsChanged += ShowHP, () => boss.OnSecretsChanged -= ShowHP);
        Bind(() => _bar.Reset(GetShare(boss.CurrentHP, boss.MaxHP)), _bar.Dispose);
        Bind(() => { }, _numbers.Clear);
        _shownHP = boss.CurrentHP;
        ShowHP();
        ShowPoison(boss.PoisonTokens);
    }

    private void HandleFormEntered(string form) => ShowPictures();

    // A state of the boss may look different.
    private void ShowPictures()
    {
        BossData data = Session.Boss.Data;
        if (data == null)
            return;
        BossFormData form = Session.Boss.Form;
        ShowPicture(_picture, form?.fightPicture != null ? form.fightPicture : data.fightPicture != null ? data.fightPicture : data.backdrop);
        ShowPicture(_widePicture, form?.banner != null ? form.banner : data.banner);
    }

    private static void ShowPicture(VisualElement element, Texture2D picture)
    {
        if (picture != null)
            element.style.backgroundImage = new StyleBackground(picture);
    }

    // The number pops up when the attack hits; the bar follows.
    private void HandleHPChanged(int hp, int maxHP) => _bar.Change(GetShare(hp, maxHP), _hits.Delay, () =>
    {
        ChangeNumber.Show(_numbers, hp - _shownHP);
        _shownHP = hp;
        ShowHP();
    });

    private static float GetShare(int hp, int maxHP) => maxHP > 0 ? Mathf.Clamp01((float)hp / maxHP) : 0;

    private void ShowHP()
    {
        bool isHidden = Session.Boss.Hides(BossSecret.Health);
        _hpLabel.text = isHidden ? "?" : _shownHP.ToString();
        _barElement.EnableInClassList("health-bar--secret", isHidden);
    }

    private void ShowPoison(int tokens)
    {
        _poisonLabel.text = tokens.ToString();
        SetVisible(_poison, tokens > 0);
    }
}
