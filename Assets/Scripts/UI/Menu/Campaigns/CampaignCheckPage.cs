using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// What is missing, and how hard every stage is.
public sealed class CampaignCheckPage
{
    private readonly CampaignTools _tools;

    public CampaignCheckPage(CampaignTools tools) => _tools = tools;

    public void Build(VisualElement form)
    {
        List<CampaignProblem> problems = CampaignCheck.Run(_tools.Content);
        List<CampaignProblem> missing = problems.Where(problem => !problem.IsHint).ToList();
        VisualElement check = EditorParts.Panel(form, Texts.Get("Prüfung"), missing.Count == 0 ? Texts.Get("Alles vollständig. Die Kampagne ist bereit.") : Texts.Get("Das fehlt noch. Ein Tipp führt zur Stelle."));
        check.name = "campaign-problems";
        AddProblems(check, missing, "ed-problem-button");

        List<CampaignProblem> hints = problems.Where(problem => problem.IsHint).ToList();
        if (hints.Count > 0)
            AddProblems(EditorParts.Panel(form, Texts.Get("Hinweise"), Texts.Get("Damit lässt sich spielen, aber vielleicht geht es noch besser.")), hints, "ce-hint-button");

        VisualElement chances = EditorParts.Panel(form, Texts.Get("Siegchancen"), Texts.Get("Zwei beliebige Helden mit dem Rang und der Beute, die sie an dieser Stelle haben. Fordernd sind etwa 50 %."));
        for (int i = 0; i < _tools.Plan.stages.Count; i++)
        {
            CampaignStage stage = _tools.Plan.stages[i];
            BossData boss = _tools.Content.FindBoss(stage);
            VisualElement row = EditorParts.Box("ce-chance-row", chances);
            EditorParts.Text(row, "ce-chance-name", $"{i + 1}. {(string.IsNullOrWhiteSpace(stage.title) ? boss?.bossName : stage.title)}").enableRichText = false;
            Label label = EditorParts.Text(row, "ce-chance", "?");
            if (boss != null && BossCheck.Run(boss).Count == 0)
                StageBossPage.ShowChance(label, new StageAnalysis(_tools.Setup.GetSimulation(), _tools.Content, i), true);
        }
    }

    private void AddProblems(VisualElement parent, IEnumerable<CampaignProblem> problems, string className)
    {
        foreach (CampaignProblem problem in problems)
            EditorParts.Button(parent, problem.Stage >= 0 ? Texts.Format($"Etappe {problem.Stage + 1}: {problem.Text}") : problem.Text, className, () => _tools.Go(CampaignEditorScreen.GetPlace(problem)), "campaign-problem");
    }
}
