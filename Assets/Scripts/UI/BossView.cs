using UnityEngine.UIElements;

// Boss name, HP bar and poison tokens.
public sealed class BossView : HudView
{
    private readonly VisualElement _hpFill;
    private readonly Label _hpLabel;
    private readonly Label _poisonLabel;

    public BossView(VisualElement root, GameSession session) : base(session)
    {
        BossController boss = session.Boss;
        _hpFill = root.Q<VisualElement>("hp-fill");
        _hpLabel = root.Q<Label>("hp-label");
        _poisonLabel = root.Q<Label>("poison-label");

        root.Q<Label>("boss-name").text = boss.BossName;
        Bind(() => boss.OnHPChanged += ShowHP, () => boss.OnHPChanged -= ShowHP);
        Bind(() => boss.OnPoisonTokensChanged += ShowPoison, () => boss.OnPoisonTokensChanged -= ShowPoison);
        ShowHP(boss.CurrentHP, boss.MaxHP);
        ShowPoison(boss.PoisonTokens);
    }

    private void ShowHP(int hp, int maxHP)
    {
        _hpLabel.text = $"{hp} / {maxHP}";
        _hpFill.style.width = new Length(maxHP > 0 ? (float)hp / maxHP * 100f : 0f, LengthUnit.Percent);
    }

    private void ShowPoison(int tokens)
    {
        _poisonLabel.text = $"Poison: {tokens}";
        _poisonLabel.EnableInClassList("poison-label--visible", tokens > 0);
    }
}
