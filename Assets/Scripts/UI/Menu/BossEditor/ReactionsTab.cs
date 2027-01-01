using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The abilities of the boss as sentences: when, only if, then, how often.
public sealed class ReactionsTab : EditorTab
{
    private readonly IReadOnlyList<BossData> _templates;
    private int _index;

    public override string Title => Texts.Get("Reaktionen");
    public override string Name => "reactions";
    public override BossArea? Area => BossArea.Reactions;

    private BossTrigger Current => _index >= 0 && _index < Boss.modularTriggers.Count ? Boss.modularTriggers[_index] : null;

    public ReactionsTab(EditorTools tools, IReadOnlyList<BossData> templates) : base(tools) => _templates = templates;

    public override void Select(int index) => _index = index;

    public override void BuildList(VisualElement list)
    {
        EditorParts.Button(list, Texts.Get("+ Neue Reaktion"), "ed-wide-button", OpenNew, "add-reaction");
        List<BossProblem> problems = BossCheck.Run(Boss);
        for (int i = 0; i < Boss.modularTriggers.Count; i++)
        {
            BossTrigger trigger = Boss.modularTriggers[i];
            if (trigger == null)
                continue;
            int index = i;
            AddItem(list, trigger.triggerName, Texts.Format($"Wenn {BossWords.Describe(trigger, Boss)}"), BossBlocks.Of(trigger).Art, i == _index,
                problems.Exists(problem => problem.Area == BossArea.Reactions && problem.Index == index), () => _index = index);
        }
    }

    public override void BuildForm(VisualElement form)
    {
        if (Current == null && Boss.modularTriggers.Count > 0)
            _index = 0;
        BossTrigger trigger = Current;
        if (trigger == null)
        {
            EditorParts.Panel(form, Texts.Get("Noch keine Reaktion"), Texts.Get("Reaktionen sind die Fähigkeiten des Bosses: Wenn etwas passiert, tut er etwas."));
            return;
        }

        foreach (BossProblem problem in BossCheck.Run(Boss).Where(problem => problem.Area == BossArea.Reactions && problem.Index == _index))
            EditorParts.Text(form, "ed-problem", problem.Text);

        EditorParts.Input(EditorParts.Row(EditorParts.Panel(form, null), Texts.Get("Name")), trigger.triggerName, false, text =>
        {
            trigger.triggerName = text;
            Draft.Touch();
        }).name = "editor-name-input";

        VisualElement when = EditorParts.Panel(form, Texts.Get("WENN"));
        VisualElement head = Tools.Blocks.AddBlock(when, trigger, Tools.Refresh);
        EditorParts.Icon(head, "art-icon-down", () => Tools.Blocks.PickKind<BossTrigger>(Texts.Get("Wenn"), ChangeKind, trigger.GetType()), "change-trigger");

        Tools.Blocks.AddList(EditorParts.Panel(form, Texts.Get("NUR WENN")), trigger.conditions, Texts.Get("Bedingung"), Tools.Refresh);
        Tools.Blocks.AddList(EditorParts.Panel(form, Texts.Get("DANN"), trigger.effects.Count == 0 ? Texts.Get("Wähle, was der Boss tut.") : null), trigger.effects, Texts.Get("Wirkung"), Tools.Refresh);

        VisualElement limit = EditorParts.Panel(form, Texts.Get("WIE OFT"));
        EditorParts.Choice(limit, Texts.Get("Höchstens"), BossWords.GetName(trigger.limit), () => Tools.Fields.PickEnum(Texts.Get("Wie oft"), trigger.limit, typeof(TriggerLimit), _ => true, chosen =>
        {
            trigger.limit = (TriggerLimit)chosen;
            Draft.Touch();
            Tools.Refresh();
        }));

        VisualElement window = EditorParts.Panel(form, Texts.Get("Fenster im Kampf"));
        EditorParts.Options(window, Texts.Get("Fenster zeigen"), new[] { Texts.Get("nein"), Texts.Get("ja") }, trigger.silent ? 0 : 1, chosen =>
        {
            trigger.silent = chosen == 0;
            Draft.Touch();
            Tools.Refresh();
        });
        if (!trigger.silent)
        {
            VisualElement row = EditorParts.Row(window, Texts.Get("Text im Fenster"));
            row.AddToClassList("ed-row--long");
            EditorParts.Input(row, trigger.popupText, true, text =>
            {
                trigger.popupText = text;
                Draft.Touch();
            }).name = "popup-text-input";
            EditorParts.Options(window, Texts.Get("Wirkung dazuschreiben"), new[] { Texts.Get("nein"), Texts.Get("ja") }, trigger.showEffects ? 1 : 0, chosen =>
            {
                trigger.showEffects = chosen == 1;
                Draft.Touch();
            });
        }
        EditorParts.Panel(form, Texts.Get("Als Satz"), BossWords.DescribeAbility(trigger, Boss)).name = "ability-sentence";
        AddListButtons(form, Boss.modularTriggers, _index, index => _index = index, BossFormat.Copy, delete => delete());
    }

    // Everything but the moment stays as it is.
    private void ChangeKind(BossBlock block)
    {
        BossTrigger before = Current;
        if (before.GetType() == block.Type)
            return;
        var now = (BossTrigger)block.Create();
        now.triggerName = before.triggerName;
        now.popupText = before.popupText;
        now.showEffects = before.showEffects;
        now.silent = before.silent;
        now.limit = before.limit;
        now.conditions = before.conditions;
        now.effects = before.effects;
        Boss.modularTriggers[_index] = now;
        Draft.Touch();
        Tools.Refresh();
    }

    private void OpenNew() => Tools.Sheet.Pick(Texts.Get("Neue Reaktion"), new List<EditorChoice>
    {
        new EditorChoice
        {
            Text = Texts.Get("Neu bauen"), Detail = Texts.Get("Zuerst wählst du, wann sie eintritt."), Art = "art-effect-special",
            OnChosen = () => Tools.Blocks.PickKind<BossTrigger>(Texts.Get("Wenn"), block => Add((BossTrigger)block.Create()))
        },
        new EditorChoice
        {
            Text = Texts.Get("Aus einer Vorlage"), Detail = Texts.Get("Übernimm eine Fähigkeit eines anderen Bosses und ändere sie."), Art = "art-icon-copy",
            OnChosen = () => Tools.Sheet.Pick(Texts.Get("Vorlage"), _templates.SelectMany(boss => boss.modularTriggers.Where(trigger => trigger != null).Select(trigger => new EditorChoice
            {
                Text = trigger.triggerName,
                Detail = BossWords.DescribeAbility(trigger, boss),
                Group = boss.bossName,
                Art = BossBlocks.Of(trigger).Art,
                OnChosen = () =>
                {
                    BossTrigger copy = BossFormat.Copy(trigger);
                    CopyNeeds(copy, boss);
                    Add(copy);
                }
            })).ToList())
        }
    });

    private void Add(BossTrigger trigger)
    {
        Boss.modularTriggers.Add(trigger);
        _index = Boss.modularTriggers.Count - 1;
        Draft.Touch();
        Tools.Refresh();
        Tools.OpenDetail();
    }

    // The ability may count something or change the state of the boss it comes from.
    private void CopyNeeds(BossTrigger trigger, BossData source)
    {
        var alone = UnityEngine.ScriptableObject.CreateInstance<BossData>();
        alone.modularTriggers.Add(trigger);
        bool Needs(BossLink link, string name) => BossLinks.FindUses(alone, link, name).Count > 0 && !BossLinks.GetNames(Boss, link).Contains(name);
        Boss.variables.AddRange(source.variables.Where(variable => Needs(BossLink.Variable, variable.name)).Select(BossFormat.Copy));
        Boss.forms.AddRange(source.forms.Where(form => Needs(BossLink.Form, form.name)).Select(BossFormat.Copy));
        Boss.parts.AddRange(source.parts.Where(part => Needs(BossLink.Part, part.name)).Select(BossFormat.Copy));
        alone.modularTriggers.Clear();
        UnityEngine.Object.Destroy(alone);
    }

    public override void BuildPreview(VisualElement preview) => Tools.Preview.AddTo(preview);
    public override void RefreshPreview() => Tools.Preview.Show(Boss, Current);
    public override void Leave() => Tools.Preview.Hide();
}
