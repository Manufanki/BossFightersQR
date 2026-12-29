using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// Everything there is to play, by category, and the place for the editors.
public sealed class OverviewScreen : MenuScreen
{
    private readonly CampaignLibrary _library;
    private readonly CampaignProgress _progress;
    private readonly Action<CampaignData> _onOpen;
    private readonly VisualElement _list;

    public OverviewScreen(VisualElement root, CampaignLibrary library, CampaignProgress progress, Action onBack,
        Action<CampaignData> onOpen) : base(root, "overview-screen")
    {
        _library = library;
        _progress = progress;
        _onOpen = onOpen;
        _list = root.Q("overview-list");
        BindClick(root.Q<Button>("overview-back-button"), onBack);
    }

    public void Refresh()
    {
        _list.Clear();
        int stars = _progress.CountStars(_library.campaigns);
        foreach (CampaignCategory category in Enum.GetValues(typeof(CampaignCategory)))
        {
            CampaignData[] campaigns = _library.campaigns.Where(campaign => campaign.category == category).ToArray();
            if (campaigns.Length > 0)
                AddSection(GetTitle(category), campaigns.Select(campaign => CreateCard(campaign, stars)));
        }

        var bossEditor = new BannerCard("Monster-Editor", null, null) { name = "boss-editor-card" };
        bossEditor.Picture.AddToClassList("art-boss-editor");
        var campaignEditor = new BannerCard("Kampagnen-Editor", null, null) { name = "campaign-editor-card" };
        campaignEditor.Picture.AddToClassList("art-campaign-editor");
        AddSection("Werkstatt", new[] { bossEditor.ComingSoon(), campaignEditor.ComingSoon() });
    }

    private BannerCard CreateCard(CampaignData campaign, int stars)
    {
        var card = new BannerCard(campaign.title, campaign.banner, () => _onOpen(campaign));
        return stars < campaign.requiredStars
            ? card.Locked(campaign.requiredStars)
            : card.WithStar(_progress.CountStars(campaign));
    }

    private void AddSection(string title, IEnumerable<BannerCard> cards)
    {
        var heading = new Label(title);
        heading.AddToClassList("section-title");
        _list.Add(heading);

        var row = new VisualElement();
        row.AddToClassList("banner-row");
        foreach (BannerCard card in cards)
            row.Add(card);
        _list.Add(row);
    }

    private static string GetTitle(CampaignCategory category)
    {
        switch (category)
        {
            case CampaignCategory.Event: return "Event";
            case CampaignCategory.Challenge: return "Herausforderungen";
            default: return "Kampagne";
        }
    }
}
