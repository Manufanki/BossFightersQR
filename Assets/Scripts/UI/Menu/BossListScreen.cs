using System;
using UnityEngine.UIElements;

// The bosses of one campaign.
public sealed class BossListScreen : MenuScreen
{
    private readonly GroupStore _groups;
    private readonly Action<CampaignData, BossData> _onOpen;
    private readonly VisualElement _backdrop;
    private readonly Label _title;
    private readonly Label _star;
    private readonly Label _group;
    private readonly VisualElement _list;

    public BossListScreen(VisualElement root, GroupStore groups, Action onBack,
        Action<CampaignData, BossData> onOpen, Action onSettings) : base(root, "boss-list-screen")
    {
        _groups = groups;
        _onOpen = onOpen;
        _backdrop = root.Q("boss-list-backdrop");
        _title = root.Q<Label>("boss-list-title");
        _star = root.Q<Label>("boss-list-star");
        _group = root.Q<Label>("boss-list-group");
        _list = root.Q("boss-list");
        BindClick(root.Q<Button>("boss-list-back-button"), onBack);
        BindClick(root.Q<Button>("boss-list-settings-button"), onSettings);
    }

    public void Refresh(CampaignData campaign)
    {
        ShowBackdrop(_backdrop, campaign.backdrop);
        _title.text = campaign.title;

        HeroGroup group = _groups.Active;
        int rank = group?.rank ?? 0;
        _star.text = rank.ToString();
        _group.text = group?.name ?? string.Empty;
        SetVisible(_star, group != null);
        SetVisible(_group, group != null);

        _list.Clear();
        foreach (CampaignBoss entry in campaign.bosses)
        {
            BossData boss = entry.boss;
            var card = new BannerCard(boss.bossName, boss.banner, () => _onOpen(campaign, boss));
            if (rank < entry.requiredStars)
                card.Locked(entry.requiredStars);
            else if (group?.GetBestVictory(boss) != null)
                card.WithStar(boss.rank);
            _list.Add(card);
        }
    }
}
