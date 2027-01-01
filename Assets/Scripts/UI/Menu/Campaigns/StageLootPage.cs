using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// The chest of a stage: cards of the game, own cards, or new ones.
public sealed class StageLootPage
{
    private const int UsualHeroes = 4;

    private readonly CampaignTools _tools;

    public StageLootPage(CampaignTools tools) => _tools = tools;

    private CampaignStage Stage => _tools.Stage;

    // The stars that fit the boss.
    private int Stars => Mathf.Clamp(_tools.Content.FindBoss(Stage)?.rank ?? _tools.Content.GetRank(_tools.Place.Stage) + 1, 1, HeroGroup.MaxRank);

    public void Build(VisualElement form)
    {
        int perHero = _tools.Plan.cardsPerHero;
        List<CardData> cards = _tools.Content.GetLoot(Stage);
        bool isLast = _tools.Plan.IsLast(Stage);
        VisualElement chest = EditorParts.Panel(form, Texts.Get("In der Truhe"), cards.Count == 0 && isLast ? Texts.Get("Nach der letzten Etappe ist die Geschichte zu Ende. Die Truhe darf leer bleiben.")
            : perHero == 1 ? Texts.Get("Nach dem Sieg nimmt jeder Held 1 dieser Karten in sein Deck.") : Texts.Format($"Nach dem Sieg nimmt jeder Held {perHero} dieser Karten in sein Deck."));
        VisualElement grid = EditorParts.Box("card-grid", chest, "stage-chest");
        foreach (CardData card in cards)
            grid.Add(CreateCard(card));
        foreach (string lost in Stage.loot.Where(name => _tools.Content.FindCard(name) == null).ToList())
        {
            EditorParts.Text(chest, "ed-problem", Texts.Get("Eine eigene Karte wurde gelöscht."));
            EditorParts.Button(chest, Texts.Get("Aus der Truhe nehmen"), "ed-button", () => _tools.Change(() => Stage.loot.Remove(lost)), "chest-remove-lost").style.alignSelf = Align.FlexStart;
        }
        foreach (CampaignProblem problem in CampaignCheck.Run(_tools.Content, _tools.Place.Stage).Where(problem => problem.StagePage == StagePage.Loot && !problem.IsHint && cards.Count > 0))
            EditorParts.Text(chest, "ed-problem", problem.Text);
        int loot = cards.Count(card => !card.isItem);
        if (loot < UsualHeroes * perHero && (loot > 0 || !isLast))
            EditorParts.Text(chest, "ce-tip", Texts.Format($"Tipp: Jede Karte gibt es nur einmal. Für {UsualHeroes} Helden braucht die Truhe mindestens {UsualHeroes * perHero} Karten."));

        VisualElement add = EditorParts.Panel(form, Texts.Get("Karte hinzufügen"));
        StageBossPage.AddWay(add, Texts.Get("Aus dem Spiel"), Texts.Get("Beutekarten und Gegenstände der Schachtel"), "art-card-back", PickGameCard, "chest-game-card");
        if (_tools.Setup.Cards.Cards.Any())
            StageBossPage.AddWay(add, Texts.Get("Aus „Meine Karten“"), Texts.Get("Karten, die du schon gebaut hast"), "art-card-editor", PickOwnCard, "chest-own-card");
        StageBossPage.AddWay(add, Texts.Get("Neu designen"), Texts.Get("Öffnet den Karten-Editor und kommt hierher zurück"), "art-effect-special", Design, "chest-new-card");
        StageBossPage.AddWay(add, Texts.Get("Zufällige Karte"), Texts.Get("Passt zum Rang des Monsters"), "art-effect-repeat", Invent, "chest-random-card");

        VisualElement fill = EditorParts.Box("ed-buttons", EditorParts.Panel(form, Texts.Get("Schnell füllen")));
        EditorParts.Button(fill, Texts.Format($"Alle Karten mit {GameCards.GetStars(Stars)}"), "ed-button", Fill, "chest-fill");
        Button empty = EditorParts.Button(fill, Texts.Get("Truhe leeren"), "ed-button", () => _tools.Change(() => Stage.loot.Clear()), "chest-empty");
        empty.AddToClassList("ed-button--danger");
        empty.SetEnabled(Stage.loot.Count > 0);
    }

    private VisualElement CreateCard(CardData card)
    {
        VisualElement entry = EditorParts.Box("ce-card");
        CustomCard own = _tools.Setup.Cards.Find(card);
        entry.Add(new CardView(card, own != null ? () => Edit(own) : (Action)null) { name = "chest-card" });
        if (own != null)
            EditorParts.Text(entry, "ce-own", Texts.Get("Eigene"));
        EditorParts.Icon(entry, "art-icon-close", () => _tools.Change(() => Stage.loot.Remove(card.name)), "chest-remove").AddToClassList("ce-card-remove");
        return entry;
    }

    // Everything that already lies in a chest of this campaign.
    private HashSet<string> Used => new HashSet<string>(_tools.Plan.stages.SelectMany(stage => stage.loot));

    private void Put(params string[] cards) => _tools.Change(() => Stage.loot.AddRange(cards));

    private void PickGameCard()
    {
        HashSet<string> used = Used;
        GameCards.Pick(_tools.Sheet, _tools.Setup.GameCards.Where(card => card != null && (card.lootStars > 0 || card.isItem) && !used.Contains(card.name)), Array.Empty<CardData>(), card => Put(card.name));
    }

    private void PickOwnCard()
    {
        HashSet<string> used = Used;
        List<CustomCard> left = _tools.Setup.Cards.Cards.Where(card => !used.Contains(card.Data.name)).ToList();
        if (left.Count == 0)
        {
            _tools.Sheet.Message(Texts.Get("Meine Karten"), Texts.Get("Alle eigenen Karten liegen schon in einer Truhe dieser Kampagne. Jede Karte gibt es nur einmal."));
            return;
        }
        foreach (CustomCard card in left)
            _tools.Setup.CardPictures.Apply(card);
        _tools.Sheet.Pick(Texts.Get("Welche Karte?"), left.Select(card => new EditorChoice
        {
            Text = card.Data.cardName, Detail = card.Data.description?.Replace("\n", " "), Picture = card.Data.picture, Art = "art-card-editor", OnChosen = () => Put(card.Data.name)
        }).ToList());
    }

    private void Design()
    {
        CardData card = MyCardsScreen.CreateEmpty();
        card.lootStars = Stars;
        CustomCard own = _tools.Setup.Cards.Add(card);
        Put(own.Data.name);
        Edit(own);
    }

    private void Edit(CustomCard card)
    {
        CampaignPlace place = _tools.Remember();
        _tools.Draft.Settle();
        _tools.Setup.OnEditCard(place, card);
    }

    private void Invent()
    {
        (CardData card, string template) = CardGenerator.Create(new SystemRandom(), Stars, _tools.Setup.GameCards);
        Put(_tools.Setup.Cards.Add(card, new BossPicture { template = template }).Data.name);
    }

    private void Fill()
    {
        HashSet<string> used = Used;
        string[] cards = HeroDeck.GetLoot(_tools.Setup.GameCards, Stars).Select(card => card.name).Where(name => !used.Contains(name)).ToArray();
        if (cards.Length > 0)
            Put(cards);
        else
            _tools.Sheet.Message(Texts.Get("Schnell füllen"), Texts.Get("Diese Karten liegen schon alle in einer Truhe dieser Kampagne."));
    }
}
