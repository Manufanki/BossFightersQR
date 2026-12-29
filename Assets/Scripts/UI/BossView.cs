using UnityEngine;
using UnityEngine.UIElements;

// The boss behind everything else, with its name, health and poison tokens.
public sealed class BossView : HudView
{
    private readonly Label _hpLabel;
    private readonly VisualElement _poison;
    private readonly Label _poisonLabel;

    public BossView(VisualElement root, GameSession session) : base(session)
    {
        BossController boss = session.Boss;
        _hpLabel = root.Q<Label>("hp-label");
        _poison = root.Q("boss-poison");
        _poisonLabel = root.Q<Label>("poison-label");

        if (boss.Data != null)
        {
            ShowPicture(root.Q("fight-picture"), boss.Data.fightPicture != null ? boss.Data.fightPicture : boss.Data.backdrop);
            // USS shows this one instead on wide screens.
            ShowPicture(root.Q("fight-picture-wide"), boss.Data.banner);
        }

        root.Q<Label>("boss-name").text = boss.BossName;
        Bind(() => boss.OnHPChanged += ShowHP, () => boss.OnHPChanged -= ShowHP);
        Bind(() => boss.OnPoisonTokensChanged += ShowPoison, () => boss.OnPoisonTokensChanged -= ShowPoison);
        ShowHP(boss.CurrentHP, boss.MaxHP);
        ShowPoison(boss.PoisonTokens);
    }

    private static void ShowPicture(VisualElement element, Texture2D picture)
    {
        if (picture != null)
            element.style.backgroundImage = new StyleBackground(picture);
    }

    private void ShowHP(int hp, int maxHP) => _hpLabel.text = hp.ToString();

    private void ShowPoison(int tokens)
    {
        _poisonLabel.text = tokens.ToString();
        SetVisible(_poison, tokens > 0);
    }
}
