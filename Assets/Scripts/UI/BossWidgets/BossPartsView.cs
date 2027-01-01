using System.Collections.Generic;
using UnityEngine.UIElements;

public sealed class BossPartsView : BossWidgetView
{
    private sealed class Column
    {
        public BossPartEntry Entry;
        public VisualElement Root;
        public WidgetBar Bar;
    }

    private readonly List<Column> _columns = new List<Column>();

    public BossPartsView(BossPartsWidget widget) : base(widget)
    {
        foreach (BossPartEntry entry in widget.parts)
        {
            var column = new Column { Entry = entry, Root = new VisualElement { pickingMode = PickingMode.Ignore }, Bar = new WidgetBar() };
            column.Root.AddToClassList("widget-part");
            AddLabel(column.Root, "widget-part-name", BossPartsWidget.GetLabel(entry));
            column.Root.Add(column.Bar);
            Body.Add(column.Root);
            _columns.Add(column);
        }
    }

    protected override void Show(IBossState state)
    {
        foreach (Column column in _columns)
        {
            BossPart part = state.Boss.GetPart(column.Entry.part);
            if (part == null)
                continue;

            column.Bar.Show(part.Health, part.MaxHealth);
            column.Root.EnableInClassList("widget-part--active", BossPartsWidget.IsActive(state.Boss, part));
            column.Root.EnableInClassList("widget-part--defeated", part.IsDefeated);
            ShowWeakness(column.Root, part);
        }
    }

    // The first active part says what it is about to do, otherwise the whole display has a hint.
    protected override string GetHint(IBossState state)
    {
        foreach (Column column in _columns)
        {
            BossPart part = state.Boss.GetPart(column.Entry.part);
            if (part == null || !BossPartsWidget.IsActive(state.Boss, part))
                continue;

            string hint = part.IsDefeated ? column.Entry.defeatedHint : column.Entry.hint;
            if (!string.IsNullOrEmpty(hint))
                return hint;
        }
        return base.GetHint(state);
    }

    private static void ShowWeakness(VisualElement column, BossPart part)
    {
        if (column.Q("widget-part-weakness") != null || !part.Data.weakness.TryGetShield(out ShieldType type))
            return;

        var icon = new VisualElement { name = "widget-part-weakness", pickingMode = PickingMode.Ignore };
        icon.AddToClassList("widget-part-weakness");
        icon.AddToClassList($"art-type-{type.ToString().ToLowerInvariant()}");
        column.Add(icon);
    }
}
