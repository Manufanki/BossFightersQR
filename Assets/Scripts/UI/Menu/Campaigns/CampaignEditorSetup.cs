using System;
using System.Collections.Generic;
using System.Linq;

// Everything the screens around own campaigns need from the menu.
public sealed class CampaignEditorSetup
{
    public CampaignStore Store;
    public BossStore Bosses;
    public CardStore Cards;
    public BossPictures BossPictures;
    public CardPictures CardPictures;
    public IReadOnlyList<BossData> StandardBosses;
    public IReadOnlyList<CampaignData> StandardCampaigns;
    public IReadOnlyList<CardData> GameCards;
    public Func<SimulationCards> GetSimulation;
    public Func<CustomCampaign, CampaignContent> Open;
    public CardPrinter Printer;
    public ICommunityService Service;

    public Action OnBack;
    // For real, with the progress of the group.
    public Action<CustomCampaign> OnPlay;
    // From this stage on, without changing any progress.
    public Action<CampaignPlace, int> OnTryOut;
    // One fight against the boss of a stage.
    public Action<CampaignPlace, int> OnTrial;
    public Action<CampaignPlace, StoryShow> OnShowStory;
    // Other editors, which lead back to this place.
    public Action<CampaignPlace, CustomBoss> OnEditBoss;
    public Action<CampaignPlace, CustomCard> OnEditCard;

    // Own cards of a campaign as a PDF.
    public void Print(CampaignContent content, EditorSheet sheet, Action onDone = null)
    {
        List<CustomCard> cards = content.GetOwnCards();
        if (cards.Count == 0)
        {
            sheet.Message(Texts.Get("Karten drucken"), Texts.Get("In dieser Kampagne liegen nur Karten des Spiels. Die nehmt ihr aus der Schachtel."));
            onDone?.Invoke();
            return;
        }
        foreach (CustomCard card in cards)
            content.CardPictures.Apply(card);
        Printer.PrintSheets(cards.Select(card => card.Data).ToList(), data => content.CardPictures.CreateForPrint(cards.Find(card => card.Data == data)), null, pdf =>
        {
            FileSaver.SavePdf(content.Plan.title, pdf);
            onDone?.Invoke();
        });
    }
}
