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
    private readonly Action _onCardLibrary;
    private readonly Action _onCommunity;
    private readonly Action _onCampaignEditor;
    private readonly Action _onCommunityCampaigns;
    private readonly Func<IEnumerable<BannerCard>> _getBegun;
    private readonly Label _groupStar;
    private readonly Label _groupName;
    private readonly VisualElement _list;

    public OverviewScreen(VisualElement root, CampaignLibrary library, GroupStore groups, Action onGroups,
        Action onQuickGame, Action<CampaignData> onOpen, Action onBossEditor, Action onCardEditor, Action onCardLibrary, Action onCommunity,
        Action onCampaignEditor, Action onCommunityCampaigns, Func<IEnumerable<BannerCard>> getBegun) : base(root, "overview-screen")
    {
        _library = library;
        _groups = groups;
        _onQuickGame = onQuickGame;
        _onOpen = onOpen;
        _onBossEditor = onBossEditor;
        _onCardEditor = onCardEditor;
        _onCardLibrary = onCardLibrary;
        _onCommunity = onCommunity;
        _onCampaignEditor = onCampaignEditor;
        _onCommunityCampaigns = onCommunityCampaigns;
        _getBegun = getBegun;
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
            // Campaigns of players that the group has begun stand beside those of the game.
            List<BannerCard> cards = campaigns.Select(campaign => CreateCard(campaign, group)).ToList();
            if (category == CampaignCategory.Campaign)
                cards.AddRange(_getBegun());
            if (cards.Count > 0)
                AddSection(GetTitle(category), cards);
        }

        var cardLibrary = new BannerCard(Texts.Get("Kartenbibliothek"), null, _onCardLibrary) { name = "card-library-card" };
        cardLibrary.Picture.AddToClassList("art-card-library");
        AddSection(Texts.Get("Eure Karten"), new[] { cardLibrary });
        AddSection(Texts.Get("Von Spielern gebaut"), new[]
        {
            CreateTile(Texts.Get("Alle Bosse"), "art-community", _onCommunity, "community-entry-card", "banner-card--half"),
            CreateTile(Texts.Get("Alle Kampagnen"), "art-campaign-editor", _onCommunityCampaigns, "community-campaigns-card", "banner-card--half")
        });
        AddSection(Texts.Get("Werkstatt"), new[]
        {
            CreateTile(Texts.Get("Monster"), "art-boss-editor", _onBossEditor, "boss-editor-card", "banner-card--third"),
            CreateTile(Texts.Get("Karten"), "art-card-editor", _onCardEditor, "card-editor-card", "banner-card--third"),
            CreateTile(Texts.Get("Kampagnen"), "art-campaign-editor", _onCampaignEditor, "campaign-editor-card", "banner-card--third")
        });
    }

    private static BannerCard CreateTile(string title, string art, Action onTap, string name, string size)
    {
        var card = new BannerCard(title, null, onTap) { name = name };
        card.Picture.AddToClassList(art);
        card.AddToClassList(size);
        return card;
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
