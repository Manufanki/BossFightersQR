using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The first screen: everything there is to play, by category, and the place for the editors. None
// of it needs a group; the button at the top chooses one.
public sealed class OverviewScreen : MenuScreen
{
    private readonly CampaignLibrary _library;
    private readonly GroupStore _groups;
    private readonly Action _onQuickGame;
    private readonly Action<CampaignData> _onOpen;
    private readonly Action _onBossEditor;
    private readonly Action _onCardEditor;
    private readonly Action _onCommunity;
    private readonly Label _groupStar;
    private readonly Label _groupName;
    private readonly VisualElement _list;

    public OverviewScreen(VisualElement root, CampaignLibrary library, GroupStore groups, Action onGroups,
        Action onQuickGame, Action<CampaignData> onOpen, Action onBossEditor, Action onCardEditor, Action onCommunity) : base(root, "overview-screen")
    {
        _library = library;
        _groups = groups;
        _onQuickGame = onQuickGame;
        _onOpen = onOpen;
        _onBossEditor = onBossEditor;
        _onCardEditor = onCardEditor;
        _onCommunity = onCommunity;
        _list = root.Q("overview-list");
        _groupStar = root.Q<Label>("overview-group-star");
        _groupName = root.Q<Label>("overview-group-name");
        BindClick(root.Q<Button>("group-button"), onGroups);
    }

    public void Refresh()
    {
        _list.Clear();
        HeroGroup group = _groups.Active;
        _groupName.text = group?.name ?? Texts.Get("Gruppe anlegen");
        _groupStar.text = (group?.rank ?? 0).ToString();
        SetVisible(_groupStar, group != null);

        var quickGame = new BannerCard(Texts.Get("Zufälliges Monster"), null, _onQuickGame) { name = "quick-game-card" };
        quickGame.Picture.AddToClassList("art-quick-game");
        AddSection(Texts.Get("Schnelles Spiel"), new[] { quickGame });

        foreach (CampaignCategory category in Enum.GetValues(typeof(CampaignCategory)))
        {
            CampaignData[] campaigns = _library.campaigns.Where(campaign => campaign.category == category).ToArray();
            if (campaigns.Length > 0)
                AddSection(GetTitle(category), campaigns.Select(campaign => CreateCard(campaign, group)));
        }

        var community = new BannerCard(Texts.Get("Alle Bosse"), null, _onCommunity) { name = "community-entry-card" };
        community.Picture.AddToClassList("art-community");
        AddSection(Texts.Get("Von Spielern gebaut"), new[] { community });

        var bossEditor = new BannerCard(Texts.Get("Monster-Editor"), null, _onBossEditor) { name = "boss-editor-card" };
        bossEditor.Picture.AddToClassList("art-boss-editor");
        var cardEditor = new BannerCard(Texts.Get("Karten-Editor"), null, _onCardEditor) { name = "card-editor-card" };
        cardEditor.Picture.AddToClassList("art-card-editor");
        var campaignEditor = new BannerCard(Texts.Get("Kampagnen-Editor"), null, null) { name = "campaign-editor-card" };
        campaignEditor.Picture.AddToClassList("art-campaign-editor");
        AddSection(Texts.Get("Werkstatt"), new[] { bossEditor, cardEditor, campaignEditor.ComingSoon() });
    }

    private BannerCard CreateCard(CampaignData campaign, HeroGroup group)
    {
        var card = new BannerCard(campaign.title, campaign.banner, () => _onOpen(campaign)) { name = "campaign-card" };
        if ((group?.rank ?? 0) < campaign.requiredStars)
            return card.Locked(campaign.requiredStars);
        return group != null ? card.WithStar(group.rank) : card;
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
            case CampaignCategory.Event: return Texts.Get("Event");
            case CampaignCategory.Challenge: return Texts.Get("Herausforderungen");
            default: return Texts.Get("Kampagne");
        }
    }
}
