using System.Collections.Generic;
using System.Linq;

// The pages of the editor, so a mistake can be shown where it was made.
public enum BossArea { General, Fight, Reactions, Displays }

// A mistake in a boss. The index is the ability or display it belongs to, or -1.
public readonly struct BossProblem
{
    public readonly BossArea Area;
    public readonly int Index;
    public readonly string Text;

    public BossProblem(BossArea area, int index, string text)
    {
        Area = area;
        Index = index;
        Text = text;
    }
}

// Everything that has to be right before somebody fights the boss.
public static class BossCheck
{
    public static List<BossProblem> Run(BossData boss)
    {
        var names = new BossNames(boss);
        names.Enter(BossArea.General);
        if (string.IsNullOrWhiteSpace(boss.bossName))
            names.Report(Texts.Get("Name"), Texts.Get("Der Boss braucht einen Namen."));

        names.Enter(BossArea.Fight);
        if (boss.maxHP < 1)
            names.Report(Texts.Get("Leben"), Texts.Get("Der Boss braucht mindestens 1 Leben."));
        if (boss.attacks.Count == 0)
            names.Report(Texts.Get("Angriffe"), Texts.Get("Der Boss braucht mindestens einen Angriff."));
        foreach (BossAttack attack in boss.attacks.Concat(boss.forms.SelectMany(form => form.attacks)))
        {
            if (string.IsNullOrWhiteSpace(attack.name))
                names.Report(Texts.Get("Angriffe"), Texts.Get("Ein Angriff hat keinen Namen."));
            if (attack.minDamage > attack.maxDamage)
                names.Report(attack.name, Texts.Get("Der kleinste Schaden ist höher als der größte."));
        }
        foreach (BossVariableData variable in boss.variables.Where(variable => BossWords.IsUsed(variable, "min") && variable.min > variable.max))
            names.Report(variable.name, Texts.Get("Der kleinste Wert ist höher als der größte."));
        CheckNames(names, Texts.Get("Variablen"), boss.variables.Select(variable => variable.name));
        CheckNames(names, Texts.Get("Zustände"), boss.forms.Select(form => form.name));
        CheckNames(names, Texts.Get("Körperteile"), boss.parts.Select(part => part.name));
        boss.FindProblems(names);
        return names.Found;
    }

    private static void CheckNames(BossNames names, string owner, IEnumerable<string> all)
    {
        foreach (IGrouping<string, string> group in all.GroupBy(name => name ?? string.Empty))
        {
            if (string.IsNullOrWhiteSpace(group.Key))
                names.Report(owner, Texts.Get("Ein Eintrag hat keinen Namen."));
            else if (group.Count() > 1)
                names.Report(owner, Texts.Format($"Den Namen „{group.Key}“ gibt es mehrfach."));
        }
    }
}
