using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// When the heroes get which item: with their rank as in the game, or wherever the players want.
public sealed class CampaignItemsPage
{
    private readonly CampaignTools _tools;

    public CampaignItemsPage(CampaignTools tools) => _tools = tools;

    private CampaignPlan Plan => _tools.Plan;
    private IEnumerable<CardData> GameItems => VirtualTable.Sort(_tools.Setup.GameCards.Where(card => card != null && card.isItem));

    public void Build(VisualElement form)
    {
        VisualElement way = EditorParts.Panel(form, Texts.Get("Gegenstände des Spiels"));
        EditorParts.Options(way, null, new[] { Texts.Get("Kommen mit dem Rang"), Texts.Get("Selbst festlegen") }, Plan.choosesItems ? 1 : 0, chosen => _tools.Change(() => SetChoice(chosen == 1)));
        EditorParts.Text(way, "ed-hint", Plan.choosesItems ? Texts.Get("Ihr bestimmt bei jedem Gegenstand, ab wann ihn die Helden haben.") : Texts.Get("Wie im Spiel: Je höher der Rang der Helden, desto mehr Gegenstände haben sie."));

        VisualElement panel = EditorParts.Panel(form, Texts.Get("Wann gibt es was?"), Texts.Get("Was nach einer Etappe kommt, liegt dort in der Truhe. Tippt auf den Knopf, um es zu ändern."));
        VisualElement grid = EditorParts.Box("card-grid", panel, "campaign-items");
        foreach (CardData item in GameItems)
            AddItem(grid, item, !Plan.choosesItems && !HasPlace(item.name));
        foreach (CardData item in Plan.CardNames.Distinct().Select(_tools.Content.FindCard).Where(card => card != null && card.isItem && card.IsMadeByPlayers).ToList())
            AddItem(grid, item, false);
        foreach (string lost in Plan.startItems.Where(name => _tools.Content.FindCard(name)?.isItem != true).ToList())
        {
            EditorParts.Text(panel, "ed-problem", _tools.Content.FindCard(lost) is CardData card ? Texts.Format($"„{card.Title}“ ist kein Gegenstand mehr.") : Texts.Get("Ein Gegenstand wurde gelöscht."));
            EditorParts.Button(panel, Texts.Get("Aus der Kampagne nehmen"), "ed-button", () => _tools.Change(() => Plan.startItems.Remove(lost)), "item-remove-lost").style.alignSelf = Align.FlexStart;
        }
        foreach (CampaignProblem problem in CampaignCheck.Run(_tools.Content).Where(problem => problem.Page == CampaignPage.Items && Plan.startItems.All(name => _tools.Content.FindCard(name)?.isItem == true)))
            EditorParts.Text(panel, "ed-problem", problem.Text);

        VisualElement add = EditorParts.Panel(form, Texts.Get("Eigener Gegenstand"));
        if (_tools.Setup.Cards.Cards.Any(card => card.Data.isItem))
            StageBossPage.AddWay(add, Texts.Get("Aus „Meine Karten“"), Texts.Get("Gegenstände, die du schon gebaut hast"), "art-card-editor", PickOwn, "item-own");
        StageBossPage.AddWay(add, Texts.Get("Neu designen"), Texts.Get("Öffnet den Karten-Editor und kommt hierher zurück"), "art-effect-special", Design, "item-new");
    }

    private bool HasPlace(string item) => Plan.startItems.Contains(item) || Plan.FindChest(item) >= 0;

    private void AddItem(VisualElement grid, CardData item, bool followsRank)
    {
        VisualElement entry = EditorParts.Box("ce-card", grid);
        CustomCard own = _tools.Setup.Cards.Find(item);
        var tile = new CardView(item, () =>
        {
            if (own != null)
                Edit(own);
            else if (!followsRank)
                PickPlace(item);
        }) { name = "campaign-item" };
        tile.EnableInClassList("card--out", !followsRank && !HasPlace(item.name));
        entry.Add(tile);
        if (own != null)
            EditorParts.Text(entry, "ce-own", Texts.Get("Eigene"));
        if (followsRank)
            EditorParts.Text(entry, "ce-item-rank", item.fromRank <= Plan.startRank ? Texts.Get("Von Anfang an") : Texts.Format($"Ab Rang {item.fromRank}"));
        else
            EditorParts.Button(entry, DescribePlace(item.name), "ed-button", () => PickPlace(item), "item-place").AddToClassList("ce-item-place");
    }

    private string DescribePlace(string item)
    {
        int chest = Plan.FindChest(item);
        return Plan.startItems.Contains(item) ? Texts.Get("Von Anfang an") : chest >= 0 ? Texts.Format($"Nach Etappe {chest + 1}") : Texts.Get("Nicht dabei");
    }

    // After the last stage nobody needs an item any more.
    private void PickPlace(CardData item)
    {
        int chest = Plan.FindChest(item.name);
        bool isStart = Plan.startItems.Contains(item.name);
        var choices = new List<EditorChoice> { new EditorChoice { Text = Texts.Get("Von Anfang an"), IsChosen = isStart, OnChosen = () => Put(item.name, CampaignPlace.Intro) } };
        for (int i = 0; i < Plan.stages.Count - 1; i++)
        {
            int stage = i;
            choices.Add(new EditorChoice { Text = Texts.Format($"Nach Etappe {i + 1}"), Detail = Plan.stages[i].title, IsChosen = !isStart && chest == i, OnChosen = () => Put(item.name, stage) });
        }
        choices.Add(new EditorChoice { Text = Texts.Get("Nicht dabei"), IsChosen = !isStart && chest < 0, OnChosen = () => _tools.Change(() => Plan.RemoveCard(item.name)) });
        _tools.Sheet.Pick(Texts.Format($"Ab wann gibt es „{item.Title}“?"), choices);
    }

    private void Put(string item, int stage) => _tools.Change(() => Place(item, stage));

    private void Place(string item, int stage)
    {
        Plan.RemoveCard(item);
        (stage >= 0 ? Plan.stages[stage].loot : Plan.startItems).Add(item);
    }

    // The choice starts with what the rank would bring.
    private void SetChoice(bool isChoice)
    {
        if (isChoice == Plan.choosesItems)
            return;
        Plan.choosesItems = isChoice;
        foreach (CardData item in GameItems)
        {
            if (!isChoice)
                Plan.RemoveCard(item.name);
            else if (item.fromRank <= Plan.startRank)
                Place(item.name, CampaignPlace.Intro);
            else if (!HasPlace(item.name))
            {
                int stage = Plan.stages.FindIndex(other => _tools.Content.GetRank(Plan.stages.IndexOf(other) + 1) >= item.fromRank);
                if (stage >= 0 && stage < Plan.stages.Count - 1)
                    Place(item.name, stage);
            }
        }
    }

    private void PickOwn()
    {
        List<CustomCard> left = _tools.Setup.Cards.Cards.Where(card => card.Data.isItem && !HasPlace(card.Data.name)).ToList();
        if (left.Count == 0)
        {
            _tools.Sheet.Message(Texts.Get("Meine Karten"), Texts.Get("Alle eigenen Gegenstände gibt es schon in dieser Kampagne."));
            return;
        }
        foreach (CustomCard card in left)
            _tools.Setup.CardPictures.Apply(card);
        _tools.Sheet.Pick(Texts.Get("Welcher Gegenstand?"), left.Select(card => new EditorChoice
        {
            Text = card.Data.cardName, Detail = card.Data.description?.Replace("\n", " "), Picture = card.Data.picture, Art = "art-card-editor", OnChosen = () => Put(card.Data.name, CampaignPlace.Intro)
        }).ToList());
    }

    private void Design()
    {
        CustomCard own = _tools.Setup.Cards.Add(MyCardsScreen.CreateEmptyItem());
        Put(own.Data.name, CampaignPlace.Intro);
        Edit(own);
    }

    private void Edit(CustomCard card)
    {
        CampaignPlace place = _tools.Remember();
        _tools.Draft.Settle();
        _tools.Setup.OnEditCard(place, card);
    }
}
