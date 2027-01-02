using System;
using System.Collections.Generic;

// Everything the card editor needs from the menu around it.
public sealed class CardEditorSetup
{
    public CardStore Store;
    public CardPictures Pictures;
    // The cards of the game.
    public IReadOnlyList<CardData> Cards;
    public Func<IReadOnlyList<BossData>> GetBosses;
    public CardPrinter Printer;
    public ICommunityService Service;
    // The campaigns that need this card, for a warning.
    public Func<string, IEnumerable<CustomCampaign>> FindCampaigns;
    public Action OnBack;
    public Action<CustomCard, BossData> OnTrial;
}
