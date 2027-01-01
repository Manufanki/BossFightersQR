using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The displays of the boss in their places, see BossWidget. Below its name also its form, the hero
// with its mark, and all parts and variables that have no display of their own.
public sealed class BossBodyView : HudView
{
    private readonly Label _form;
    private readonly VisualElement _chips;
    private readonly IBossState _state;
    private readonly List<BossWidget> _widgets = new List<BossWidget>();
    private readonly List<BossWidgetView> _views = new List<BossWidgetView>();

    public BossBodyView(VisualElement root, GameSession session) : base(session)
    {
        _form = root.Q<Label>("boss-form");
        _chips = root.Q("boss-chips");

        _state = new BossWidgetState(session);

        BossController boss = session.Boss;
        AddWidgets(root, boss.Data);
        Bind(() => boss.OnFormEntered += ShowForm, () => boss.OnFormEntered -= ShowForm);
        Bind(() => boss.OnPartsChanged += ShowChips, () => boss.OnPartsChanged -= ShowChips);
        Bind(() => boss.OnVariableChanged += HandleVariableChanged, () => boss.OnVariableChanged -= HandleVariableChanged);
        Bind(() => boss.OnMarkedHeroChanged += ShowChips, () => boss.OnMarkedHeroChanged -= ShowChips);
        Bind(() => session.OnRoundChanged += HandleNumberChanged, () => session.OnRoundChanged -= HandleNumberChanged);
        Bind(() => session.OnCurrentPlayerChanged += HandleHeroChanged, () => session.OnCurrentPlayerChanged -= HandleHeroChanged);
        Bind(() => boss.OnHPChanged += HandleHealthChanged, () => boss.OnHPChanged -= HandleHealthChanged);
        Bind(() => boss.OnPoisonTokensChanged += HandleNumberChanged, () => boss.OnPoisonTokensChanged -= HandleNumberChanged);
        Bind(() => boss.OnShieldChanged += HandleShieldChanged, () => boss.OnShieldChanged -= HandleShieldChanged);
        Bind(() => boss.OnShieldMarkChanged += HandleMarkChanged, () => boss.OnShieldMarkChanged -= HandleMarkChanged);
        ShowForm(boss.FormName);
    }

    private void AddWidgets(VisualElement root, BossData data)
    {
        foreach (BossWidgetSlot slot in Enum.GetValues(typeof(BossWidgetSlot)))
            root.Q($"boss-slot-{slot.ToString().ToLowerInvariant()}").Clear();
        if (data == null)
            return;

        foreach (BossWidget widget in data.widgets.Where(widget => widget != null))
        {
            BossWidgetView view = BossWidgetViews.Create(widget);
            root.Q($"boss-slot-{widget.slot.ToString().ToLowerInvariant()}").Add(view.Root);
            _widgets.Add(widget);
            _views.Add(view);
        }
    }

    private void HandleNumberChanged(int number) => ShowWidgets();
    private void HandleHeroChanged(Player hero) => ShowWidgets();
    private void HandleHealthChanged(int hp, int maxHP) => ShowWidgets();
    private void HandleShieldChanged(ShieldType type, int value) => ShowWidgets();
    private void HandleMarkChanged(ShieldType type, ShieldMark mark) => ShowWidgets();

    private void ShowWidgets()
    {
        foreach (BossWidgetView view in _views)
            view.Refresh(_state);
    }

    private void ShowForm(string form)
    {
        _form.text = form;
        SetVisible(_form, !string.IsNullOrEmpty(form));
        ShowChips();
    }

    private void HandleVariableChanged(string variable, decimal before, decimal now) => ShowChips();

    private void ShowChips()
    {
        ShowWidgets();
        _chips.Clear();
        BossController boss = Session.Boss;
        BossWidget[] shown = _widgets.Where(widget => widget.IsVisible(_state)).ToArray();
        foreach (BossPart part in boss.Parts)
        {
            bool isDefeated = part.IsDefeated;
            // Parts of another form, and servants who have not come yet, would only confuse.
            if (!boss.IsPresent(part) && !(isDefeated && IsPartOfForm(part)))
                continue;
            if (shown.Any(widget => widget.ShowsPart(part.Name)))
                continue;

            VisualElement chip = AddChip(part.Name, part.Health.ToString());
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("boss-chip-fill");
            fill.style.width = Length.Percent(100f * part.Health / part.MaxHealth);
            chip.Insert(0, fill);
            chip.EnableInClassList("boss-chip--defeated", isDefeated);
            chip.EnableInClassList("boss-chip--guard", part == boss.Guard);
            if (part.Data.weakness.TryGetShield(out ShieldType type))
                AddIcon(chip, $"art-type-{type.ToString().ToLowerInvariant()}");
        }
        foreach (KeyValuePair<string, decimal> variable in boss.Variables.Where(entry => entry.Value != 0 && boss.IsVisibleVariable(entry.Key)
            && !shown.Any(widget => widget.ShowsVariable(entry.Key))))
            AddChip(variable.Key, boss.Data.FindVariable(variable.Key)?.type == BossVariableType.YesNo ? string.Empty : GameText.GetNumber(variable.Value)).AddToClassList("boss-chip--counter");
        if (boss.MarkedHero != null)
            AddChip($"{boss.HeroMark}:", boss.MarkedHero.DisplayName).AddToClassList("boss-chip--counter");
    }

    private bool IsPartOfForm(BossPart part) => !part.Data.startsDefeated
        && (string.IsNullOrEmpty(part.Data.form) || part.Data.form == Session.Boss.FormName);

    private VisualElement AddChip(string name, string value)
    {
        var chip = new VisualElement { name = "boss-chip", pickingMode = PickingMode.Ignore };
        chip.AddToClassList("boss-chip");
        var label = new Label($"{name} {value}".TrimEnd()) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("boss-chip-label");
        chip.Add(label);
        _chips.Add(chip);
        return chip;
    }

    private static void AddIcon(VisualElement chip, string art)
    {
        var icon = new VisualElement { pickingMode = PickingMode.Ignore };
        icon.AddToClassList("boss-chip-icon");
        icon.AddToClassList(art);
        chip.Add(icon);
    }
}
