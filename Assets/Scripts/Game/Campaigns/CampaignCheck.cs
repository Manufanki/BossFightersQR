using System.Collections.Generic;
using System.Linq;

// Something that is missing in a campaign, and where.
public sealed class CampaignProblem
{
    public CampaignPage Page;
    public int Stage = CampaignPlace.Nowhere;
    public StagePage StagePage;
    public string Text;
    // Worth a look, but the campaign can be played.
    public bool IsHint;
}

// Everything that has to be right before somebody plays the campaign.
public static class CampaignCheck
{
    // So many heroes fit to the usual box.
    private const int UsualHeroes = 4;

    public static List<CampaignProblem> Run(CampaignContent content)
    {
        CampaignPlan plan = content.Plan;
        var problems = new List<CampaignProblem>();
        if (string.IsNullOrWhiteSpace(plan.title))
            problems.Add(new CampaignProblem { Page = CampaignPage.General, Text = Texts.Get("Die Kampagne braucht einen Namen.") });
        if (plan.stages.Count == 0)
            problems.Add(new CampaignProblem { Text = Texts.Get("Die Kampagne braucht mindestens eine Etappe.") });
        foreach (string name in plan.startItems)
            foreach (string problem in CheckStartItem(content.FindCard(name)))
                problems.Add(new CampaignProblem { Page = CampaignPage.Items, Text = problem });
        for (int i = 0; i < plan.stages.Count; i++)
            problems.AddRange(Run(content, i));
        return problems;
    }

    private static IEnumerable<string> CheckStartItem(CardData card)
    {
        if (card == null)
            return new[] { Texts.Get("Ein Gegenstand wurde gelöscht.") };
        if (!card.isItem)
            return new[] { Texts.Format($"„{card.Title}“ ist kein Gegenstand mehr.") };
        return card.IsMadeByPlayers ? CardCheck.Run(card).Select(problem => Texts.Format($"{card.Title}: {problem}")) : Enumerable.Empty<string>();
    }

    public static List<CampaignProblem> Run(CampaignContent content, int index)
    {
        CampaignPlan plan = content.Plan;
        CampaignStage stage = plan.stages[index];
        var problems = new List<CampaignProblem>();
        void Add(StagePage page, string text, bool isHint = false) => problems.Add(new CampaignProblem { Stage = index, StagePage = page, Text = text, IsHint = isHint });

        if (string.IsNullOrWhiteSpace(stage.title))
            Add(StagePage.Story, Texts.Get("Die Etappe hat keinen Titel."), true);
        if (stage.before.Concat(stage.after).Any(page => string.IsNullOrWhiteSpace(page.text)))
            Add(StagePage.Story, Texts.Get("Eine Seite der Story hat keinen Text."), true);

        BossData boss = content.FindBoss(stage);
        if (stage.boss.Length == 0)
            Add(StagePage.Boss, Texts.Get("Das Monster fehlt."));
        else if (boss == null)
            Add(StagePage.Boss, Texts.Get("Das Monster wurde gelöscht."));
        else
        {
            foreach (BossProblem problem in BossCheck.Run(boss))
                Add(StagePage.Boss, Texts.Format($"{boss.bossName}: {problem.Text}"));
            if (boss.rank < content.GetRank(index))
                Add(StagePage.Boss, Texts.Get("Das Monster ist schwächer als die Helden an dieser Stelle."), true);
        }

        if (stage.loot.Count == 0 && !plan.IsLast(stage))
            Add(StagePage.Loot, Texts.Get("Die Beute fehlt."));
        if (stage.loot.Any(name => content.FindCard(name) == null))
            Add(StagePage.Loot, Texts.Get("Eine Karte der Truhe wurde gelöscht."));
        List<CardData> loot = content.GetLoot(stage);
        foreach (CardData card in loot)
        {
            foreach (string problem in card.IsMadeByPlayers ? CardCheck.Run(card) : new List<string>())
                Add(StagePage.Loot, Texts.Format($"{card.Title}: {problem}"));
            if (plan.stages.Take(index).Any(other => other.loot.Contains(card.name)))
                Add(StagePage.Loot, Texts.Format($"„{card.Title}“ liegt schon in einer früheren Truhe. Jede Karte gibt es nur einmal."));
            if (plan.startItems.Contains(card.name))
                Add(StagePage.Loot, Texts.Format($"„{card.Title}“ haben die Helden schon von Anfang an."));
        }
        int cards = loot.Count(card => !card.isItem);
        if (cards > 0 && cards < UsualHeroes * plan.cardsPerHero)
            Add(StagePage.Loot, Texts.Format($"Für {UsualHeroes} Helden braucht die Truhe mindestens {UsualHeroes * plan.cardsPerHero} Karten."), true);
        return problems;
    }

    public static bool IsReady(CampaignContent content) => Run(content).All(problem => problem.IsHint);
}
