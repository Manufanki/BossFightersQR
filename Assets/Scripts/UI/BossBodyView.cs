using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// Below the name of the boss: its form, its parts with their health, the counters the players
// may see, and the hero with its mark. Empty for a boss without any of them.
public sealed class BossBodyView : HudView
{
    private readonly Label _form;
    private readonly VisualElement _chips;

    public BossBodyView(VisualElement root, GameSession session) : base(session)
    {
        _form = root.Q<Label>("boss-form");
        _chips = root.Q("boss-chips");

        BossController boss = session.Boss;
        Bind(() => boss.OnFormEntered += ShowForm, () => boss.OnFormEntered -= ShowForm);
        Bind(() => boss.OnPartsChanged += ShowChips, () => boss.OnPartsChanged -= ShowChips);
        Bind(() => boss.OnCounterChanged += HandleCounterChanged, () => boss.OnCounterChanged -= HandleCounterChanged);
        Bind(() => boss.OnMarkedHeroChanged += ShowChips, () => boss.OnMarkedHeroChanged -= ShowChips);
        ShowForm(boss.FormName);
        ShowChips();
    }

    private void ShowForm(string form)
    {
        _form.text = form;
        SetVisible(_form, !string.IsNullOrEmpty(form));
    }

    private void HandleCounterChanged(string counter, int before, int now) => ShowChips();

    private void ShowChips()
    {
        _chips.Clear();
        BossController boss = Session.Boss;
        foreach (BossPart part in boss.Parts)
        {
            bool isDefeated = part.IsDefeated;
            // Parts of another form, and servants who have not come yet, would only confuse.
            if (!boss.IsPresent(part) && !(isDefeated && IsPartOfForm(part)))
                continue;

            VisualElement chip = AddChip(part.Name, part.Health.ToString());
            chip.EnableInClassList("boss-chip--defeated", isDefeated);
            chip.EnableInClassList("boss-chip--guard", part == boss.Guard);
            if (part.Data.weakness.TryGetShield(out ShieldType type))
                AddIcon(chip, $"art-type-{type.ToString().ToLowerInvariant()}");
        }
        foreach (KeyValuePair<string, int> counter in boss.Counters.Where(entry => entry.Value != 0 && BossController.IsVisibleCounter(entry.Key)))
            AddChip(counter.Key, counter.Value.ToString()).AddToClassList("boss-chip--counter");
        if (boss.MarkedHero != null)
            AddChip($"{boss.HeroMark}:", boss.MarkedHero.DisplayName).AddToClassList("boss-chip--counter");
    }

    private bool IsPartOfForm(BossPart part) => !part.Data.startsDefeated
        && (string.IsNullOrEmpty(part.Data.form) || part.Data.form == Session.Boss.FormName);

    private VisualElement AddChip(string name, string value)
    {
        var chip = new VisualElement { name = "boss-chip", pickingMode = PickingMode.Ignore };
        chip.AddToClassList("boss-chip");
        var label = new Label($"{name} {value}") { pickingMode = PickingMode.Ignore };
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
