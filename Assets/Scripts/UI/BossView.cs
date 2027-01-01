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

        if (boss.Data != null)
        {
            ShowPicture(root.Q("fight-picture"), boss.Data.fightPicture != null ? boss.Data.fightPicture : boss.Data.backdrop);
            // USS shows this one instead on wide screens.
            ShowPicture(root.Q("fight-picture-wide"), boss.Data.banner);
        }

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
