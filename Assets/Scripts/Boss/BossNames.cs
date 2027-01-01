using System.Collections.Generic;
using System.Linq;

// Finds names of forms, parts and variables that nothing in the boss data has.
public sealed class BossNames
{
    private readonly BossData _boss;
    private BossArea _area;
    private int _index = -1;

    public List<BossProblem> Found { get; } = new List<BossProblem>();
    public string Owner { get; set; }

    public BossNames(BossData boss) => _boss = boss;

    public List<string> Problems => Found.Select(problem => problem.Text).ToList();

    // Everything reported from now on belongs here.
    public void Enter(BossArea area, int index = -1)
    {
        _area = area;
        _index = index;
    }

    public void Report(string owner, string problem) => Found.Add(new BossProblem(_area, _index, $"{owner}: {problem}"));

    public void CheckForm(string form) => CheckForm(Owner, form);
    public void CheckPart(string part)
    {
        if (_boss.FindPart(part) == null)
            Report(Owner, Texts.Format($"Der Körperteil „{part}“ fehlt."));
    }

    // An empty name stands for the boss without a form.
    public void CheckForm(string owner, string form)
    {
        if (!string.IsNullOrEmpty(form) && _boss.FindForm(form) == null)
            Report(owner, Texts.Format($"Der Zustand „{form}“ fehlt."));
    }

    public void CheckVariable(string variable)
    {
        if (string.IsNullOrEmpty(variable))
            Report(Owner, Texts.Get("Es ist keine Variable gewählt."));
        else if (_boss.FindVariable(variable) == null)
            Report(Owner, Texts.Format($"Die Variable „{variable}“ fehlt."));
    }
}
