using System.Collections.Generic;

// Finds names of forms, parts and variables that nothing in the boss data has.
public sealed class BossNames
{
    private readonly BossData _boss;

    public List<string> Problems { get; } = new List<string>();
    public string Owner { get; set; }

    public BossNames(BossData boss) => _boss = boss;

    public void Report(string owner, string problem) => Problems.Add($"{owner}: {problem}");

    public void CheckForm(string form) => CheckForm(Owner, form);
    public void CheckPart(string part)
    {
        if (_boss.FindPart(part) == null)
            Report(Owner, $"Der Körperteil „{part}“ fehlt.");
    }

    // An empty name stands for the boss without a form.
    public void CheckForm(string owner, string form)
    {
        if (!string.IsNullOrEmpty(form) && _boss.FindForm(form) == null)
            Report(owner, $"Der Zustand „{form}“ fehlt.");
    }

    public void CheckVariable(string variable)
    {
        if (string.IsNullOrEmpty(variable))
            Report(Owner, "Es ist keine Variable gewählt.");
        else if (_boss.FindVariable(variable) == null)
            Report(Owner, $"Die Variable „{variable}“ fehlt.");
    }
}
