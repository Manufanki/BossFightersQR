using System;
using UnityEngine.UIElements;

// The bosses of one campaign.
public sealed class BossListScreen : MenuScreen
{
    private readonly CampaignLibrary _library;
    private readonly CampaignProgress _progress;
    private readonly Action<CampaignData, BossData> _onOpen;
    private readonly VisualElement _backdrop;
    private readonly Label _title;
    private readonly Label _stars;
    private readonly VisualElement _list;

    public BossListScreen(VisualElement root, CampaignLibrary library, CampaignProgress progress, Action onBack,
        Action<CampaignData, BossData> onOpen, Action onSettings) : base(root, "boss-list-screen")
    {
        _library = library;
        _progress = progress;
        _onOpen = onOpen;
        _backdrop = root.Q("boss-list-backdrop");
        _title = root.Q<Label>("boss-list-title");
        _stars = root.Q<Label>("boss-list-stars");
        _list = root.Q("boss-list");
        BindClick(root.Q<Button>("boss-list-back-button"), onBack);
        BindClick(root.Q<Button>("boss-list-settings-button"), onSettings);
    }

    public void Refresh(CampaignData campaign)
    {
        ShowBackdrop(_backdrop, campaign.backdrop);
        _title.text = campaign.title;
        _stars.text = _progress.CountStars(campaign).ToString();

        int stars = _progress.CountStars(_library.campaigns);
        _list.Clear();
        foreach (CampaignBoss entry in campaign.bosses)
        {
            BossData boss = entry.boss;
            var card = new BannerCard(boss.bossName, boss.banner, () => _onOpen(campaign, boss));
            if (stars < entry.requiredStars)
                card.Locked(entry.requiredStars);
            else if (_progress.GetBestVictory(boss).HasValue)
                card.WithStar(1);
            _list.Add(card);
        }
    }
}
