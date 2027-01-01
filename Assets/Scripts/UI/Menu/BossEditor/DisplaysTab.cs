using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The displays of the boss on the fight screen: bars, steps, parts and countdowns.
public sealed class DisplaysTab : EditorTab
{
    private int _index;
    private VisualElement _test;

    public override string Title => Texts.Get("Anzeigen");
    public override string Name => "displays";
    public override BossArea? Area => BossArea.Displays;

    private BossWidget Current => _index >= 0 && _index < Boss.widgets.Count ? Boss.widgets[_index] : null;

    public DisplaysTab(EditorTools tools) : base(tools) { }

    public override void Select(int index) => _index = index;

    public override void BuildList(VisualElement list)
    {
        EditorParts.Button(list, Texts.Get("+ Neue Anzeige"), "ed-wide-button", () => Tools.Blocks.PickKind<BossWidget>(Texts.Get("Neue Anzeige"), Add), "add-display");
        List<BossProblem> problems = BossCheck.Run(Boss);
        for (int i = 0; i < Boss.widgets.Count; i++)
        {
            BossWidget widget = Boss.widgets[i];
            if (widget == null)
                continue;
            int index = i;
            AddItem(list, string.IsNullOrEmpty(widget.title) ? BossBlocks.Of(widget).Name : widget.title, $"{BossWords.Describe(widget, Boss)}, {BossWords.GetName(widget.slot)}",
                BossBlocks.Of(widget).Art, i == _index, problems.Exists(problem => problem.Area == BossArea.Displays && problem.Index == index), () => _index = index);
        }
    }

    private void Add(BossBlock block)
    {
        var widget = (BossWidget)block.Create();
        widget.slot = widget.Slots[0];
        if (widget is BossPartsWidget parts)
            parts.parts.AddRange(Boss.parts.Select(part => new BossPartEntry { part = part.name }));
        else if (widget is BossValueWidget number && Boss.variables.Count > 0)
            number.value.name = Boss.variables[0].name;
        if (widget is BossBarWidget bar)
            bar.max = 10;
        Boss.widgets.Add(widget);
        _index = Boss.widgets.Count - 1;
        Draft.Touch();
        Tools.Refresh();
        Tools.OpenDetail();
    }

    public override void BuildForm(VisualElement form)
    {
        if (Current == null && Boss.widgets.Count > 0)
            _index = 0;
        BossWidget widget = Current;
        if (widget == null)
        {
            EditorParts.Panel(form, Texts.Get("Noch keine Anzeige"), Texts.Get("Anzeigen machen auf dem Kampfbild sichtbar, was sich der Boss merkt. Ohne sie stehen Variablen und Körperteile als Text unter seinem Namen."));
            return;
        }

        foreach (BossProblem problem in BossCheck.Run(Boss).Where(problem => problem.Area == BossArea.Displays && (problem.Index == _index || problem.Index < 0)))
            EditorParts.Text(form, "ed-problem", problem.Text);

        var target = new FieldTarget(widget, Tools.Refresh);
        VisualElement what = EditorParts.Panel(form, BossBlocks.Of(widget).Name);
        Tools.Blocks.AddBlock(what, widget, Tools.Refresh);
        Tools.Fields.AddRow(what, target, target.Find("title"));
        if (widget.Slots.Count > 1)
            Tools.Fields.AddRow(what, target, target.Find("slot"));
        else
            EditorParts.Text(what, "ed-hint", Texts.Format($"Platz: {BossWords.GetName(widget.Slots[0])}"));

        VisualElement look = EditorParts.Panel(form, Texts.Get("Aussehen"));
        AddSwatches(look, Texts.Get("Farbe"), typeof(BossWidgetColor), widget.color, color => $"widget-color--{color.ToString().ToLowerInvariant()}", color => widget.color = (BossWidgetColor)color);
        AddSwatches(look, Texts.Get("Symbol"), typeof(BossWidgetSymbol), widget.symbol, symbol => $"widget-symbol--{symbol.ToString().ToLowerInvariant()}", symbol => widget.symbol = (BossWidgetSymbol)symbol);

        if (widget is BossPartsWidget parts)
            AddParts(form, parts);

        VisualElement hint = EditorParts.Panel(form, Texts.Get("Hinweis"), Texts.Get("{zahl} steht für einen Wert, den du darunter wählst."));
        TextField text = EditorParts.Input(hint, widget.hint, false, _ => { });
        text.isDelayed = true;
        text.RegisterValueChangedCallback(change =>
        {
            widget.hint = change.newValue;
            Draft.Touch();
            Tools.Refresh();
        });
        if ((widget.hint ?? string.Empty).Replace("{number}", "{zahl}").Contains("{zahl}"))
            Tools.Fields.AddRow(hint, target, target.Find("hintValue"));

        Tools.Blocks.AddList(EditorParts.Panel(form, Texts.Get("Nur sichtbar, wenn")), widget.conditions, Texts.Get("Bedingung"), Tools.Refresh);
        AddListButtons(form, Boss.widgets, _index, index => _index = index, BossFormat.Copy, delete => delete());
    }

    private void AddSwatches(VisualElement parent, string caption, Type type, Enum current, Func<Enum, string> art, Action<Enum> write)
    {
        VisualElement row = EditorParts.Row(parent, caption);
        row.AddToClassList("ed-row--long");
        VisualElement swatches = EditorParts.Box("ed-checks", row);
        foreach (Enum choice in Enum.GetValues(type))
        {
            Button button = EditorParts.Button(swatches, string.Empty, "ed-swatch", () =>
            {
                write(choice);
                Draft.Touch();
                Tools.Refresh();
            });
            button.tooltip = BossWords.GetName(choice);
            button.EnableInClassList("ed-swatch--chosen", Equals(choice, current));
            // The colours are those of a reached step, see BossWidgetStyle.uss.
            bool isColor = type == typeof(BossWidgetColor);
            if (isColor)
                button.AddToClassList(art(choice));
            EditorParts.Picture(button, isColor ? "ed-swatch-color" : "ed-swatch-symbol", isColor ? "widget-step--reached" : art(choice));
        }
    }

    private void AddParts(VisualElement form, BossPartsWidget widget)
    {
        VisualElement panel = EditorParts.Panel(form, Texts.Get("Körperteile"));
        foreach (BossPartEntry entry in widget.parts.ToArray())
        {
            VisualElement box = EditorParts.Box("ed-branch", panel);
            var target = new FieldTarget(entry, Tools.Refresh);
            Tools.Fields.AddRows(box, target, "part", "label", "hint", "defeatedHint");
            EditorParts.Button(box, Texts.Get("Entfernen"), "ed-add", () =>
            {
                widget.parts.Remove(entry);
                Draft.Touch();
                Tools.Refresh();
            });
        }
        EditorParts.Button(panel, Texts.Get("+ Körperteil"), "ed-add", () => Tools.Fields.PickName(Texts.Get("Körperteil"), BossLink.Part, null, null, name =>
        {
            widget.parts.Add(new BossPartEntry { part = name });
            Draft.Touch();
            Tools.Refresh();
        }));
    }

    public override void BuildPreview(VisualElement preview)
    {
        Tools.Preview.AddTo(preview);
        _test = EditorParts.Box("ed-test", preview);
    }

    // Shows how the display behaves while its value changes.
    public override void RefreshPreview()
    {
        Tools.Preview.Show(Boss, null, conditions: Current?.conditions);
        if (_test == null)
            return;
        _test.Clear();
        foreach (string name in GetShownVariables().Distinct().Take(2))
        {
            BossVariableData variable = Boss.FindVariable(name);
            if (variable == null)
                continue;
            bool isYesNo = variable.type == BossVariableType.YesNo;
            float min = isYesNo ? 0 : variable.hasLimits ? variable.min : 0;
            float most = isYesNo ? 1 : variable.hasLimits && variable.max <= 30 ? variable.max : Current is BossBarWidget bar && bar.max > 0 ? bar.max : Current is BossStepsWidget steps ? steps.steps + 2 : 20;
            EditorParts.Slider(_test, Texts.Format($"Testen: {name}"), (float)variable.Start, min, Math.Max(min + 1, most), value => variable.Describe(BossController.FitVariable(variable, BossNumber.From(value))),
                value => Tools.Preview.Session?.Boss.SetVariable(name, BossNumber.From(value)));
        }
    }

    private IEnumerable<string> GetShownVariables()
    {
        if (!(Current is BossValueWidget widget))
            yield break;
        if (widget.value.mode == BossEffectValue.Mode.Variable)
            yield return widget.value.name;
        if (widget.value.operation != BossOperation.None && widget.value.second.mode == BossEffectValue.Mode.Variable)
            yield return widget.value.second.name;
    }

    public override void Leave() => Tools.Preview.Hide();
}
