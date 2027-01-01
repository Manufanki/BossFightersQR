using UnityEngine.UIElements;

// Everything that belongs to the whole campaign.
public sealed class CampaignGeneralPage
{
    private const int LongestTitle = 40;
    private const int LongestDescription = 300;

    private readonly CampaignTools _tools;

    public CampaignGeneralPage(CampaignTools tools) => _tools = tools;

    public void Build(VisualElement form)
    {
        CampaignPlan plan = _tools.Plan;
        VisualElement title = EditorParts.Panel(form, Texts.Get("Titel und Bild"));
        Label name = null;
        EditorParts.Input(EditorParts.Row(title, Texts.Get("Name")), plan.title, false, text => _tools.Change(() =>
        {
            plan.title = text;
            name.text = text;
        }, false), LongestTitle).name = "campaign-name-input";
        VisualElement picture = EditorParts.Box("ce-picture", title);
        picture.Add(new StoryPictureView(_tools.Content.GetImage(plan.cover, null, true)));
        name = EditorParts.Text(picture, "banner-title", plan.title);
        name.enableRichText = false;
        new StoryPictureEditor(_tools).Add(title, plan.cover, null);

        EditorParts.Input(EditorParts.Panel(form, Texts.Get("Beschreibung")), plan.description, true, text => _tools.Change(() => plan.description = text, false), LongestDescription).name = "campaign-description-input";

        VisualElement heroes = EditorParts.Panel(form, Texts.Get("Helden"));
        EditorParts.Number(heroes, Texts.Get("Rang am Anfang"), plan.startRank, 0, HeroGroup.MaxRank, true, rank => _tools.Change(() => plan.startRank = (int)rank, false));
        EditorParts.Text(heroes, "ed-hint", Texts.Get("Jede Gruppe spielt die Kampagne mit eigenem Rang und eigener Beute. Der Rang steigt mit jedem Monster."));

        VisualElement loot = EditorParts.Panel(form, Texts.Get("Beute"));
        EditorParts.Number(loot, Texts.Get("Karten je Held und Truhe"), plan.cardsPerHero, 1, CampaignPlan.MostCardsPerHero, true, cards => _tools.Change(() => plan.cardsPerHero = (int)cards, false));
        Button print = null;
        print = EditorParts.Button(loot, Texts.Get("Alle Karten der Kampagne drucken"), "ed-button", () =>
        {
            print.SetEnabled(false);
            _tools.Setup.Print(_tools.Content, _tools.Sheet, () => print.SetEnabled(true));
        }, "print-campaign-button");
        print.style.alignSelf = Align.FlexStart;
        EditorParts.Text(loot, "ed-hint", Texts.Get("Druckt eure eigenen Karten, vier auf ein Blatt A4. Karten des Spiels nehmt ihr aus der Schachtel."));
    }
}
