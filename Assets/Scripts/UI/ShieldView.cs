using System.Collections.Generic;
using UnityEngine.UIElements;

// The three shields, which appear with the plan of the boss: their value, their mark, whether a matching attack was played this round, and
// the shield selection for Shield Strike.
public sealed class ShieldView : HudView
{
    private readonly Dictionary<ShieldType, VisualElement> _icons = new Dictionary<ShieldType, VisualElement>();
    private readonly Dictionary<ShieldType, Label> _labels = new Dictionary<ShieldType, Label>();
    private readonly Dictionary<ShieldType, VisualElement> _marks = new Dictionary<ShieldType, VisualElement>();

    public ShieldView(VisualElement root, GameSession session) : base(session)
    {
        foreach (ShieldType type in ShieldSet.AllTypes)
        {
            string prefix = type.ToString().ToLowerInvariant();
            VisualElement icon = root.Q<VisualElement>($"{prefix}-shield-icon");
            _icons[type] = icon;
            _labels[type] = root.Q<Label>($"{prefix}-shield-label");

            _marks[type] = new VisualElement { name = "shield-mark", pickingMode = PickingMode.Ignore };
            icon.Add(_marks[type]);
            ShowMark(type, session.Boss.GetShieldMark(type));
            Bind(() => { }, _marks[type].RemoveFromHierarchy);

            EventCallback<ClickEvent> onClick = _ => Session.TrySelectShieldTarget(type);
            Bind(() => icon.RegisterCallback(onClick), () => icon.UnregisterCallback(onClick));
            ShowValue(type, session.Boss.GetShield(type));
        }

        Bind(() => session.Boss.OnShieldChanged += ShowValue, () => session.Boss.OnShieldChanged -= ShowValue);
        Bind(() => session.Boss.OnShieldMarkChanged += ShowMark, () => session.Boss.OnShieldMarkChanged -= ShowMark);
        Bind(() => session.OnAttackEffectExecuted += HandleAttack, () => session.OnAttackEffectExecuted -= HandleAttack);
        Bind(() => session.OnPhaseChanged += HandlePhaseChanged, () => session.OnPhaseChanged -= HandlePhaseChanged);
        Bind(() => session.Dialogs.OnShieldSelectionChanged += SetSelectable, () => session.Dialogs.OnShieldSelectionChanged -= SetSelectable);
        VisualElement row = root.Q("shield-row");
        void ShowPlan() => row.EnableInClassList("shield-row--hidden", !session.IsPlanVisible);
        Bind(() => session.OnPlanVisibilityChanged += ShowPlan, () => session.OnPlanVisibilityChanged -= ShowPlan);
        ShowPlan();
        ShowPlayedAttacks();
        SetSelectable(session.Dialogs.IsSelectingShield);
    }

    private void ShowValue(ShieldType type, int value) => _labels[type].text = value.ToString();

    // What happens when the shield breaks.
    private void ShowMark(ShieldType type, ShieldMark mark)
    {
        VisualElement element = _marks[type];
        element.ClearClassList();
        element.AddToClassList("shield-mark");
        if (mark != ShieldMark.None)
            element.AddToClassList(GetArtClass(mark));
        SetVisible(element, mark != ShieldMark.None);
    }

    private static string GetArtClass(ShieldMark mark)
    {
        switch (mark)
        {
            case ShieldMark.Spikes: return "art-claw";
            case ShieldMark.Special: return "art-skull";
            default: return $"art-status-{mark.ToString().ToLowerInvariant()}";
        }
    }

    private void HandleAttack(DamageType type, int amount) => ShowPlayedAttacks();

    private void HandlePhaseChanged(GamePhase phase) => ShowPlayedAttacks();

    // A highlighted icon means Supports of this type work this round.
    private void ShowPlayedAttacks()
    {
        foreach (KeyValuePair<ShieldType, VisualElement> entry in _icons)
            entry.Value.EnableInClassList("shield--active", Session.WasAttackTypePlayedThisRound((DamageType)entry.Key));
    }

    private void SetSelectable(bool selectable)
    {
        foreach (VisualElement icon in _icons.Values)
            icon.EnableInClassList("shield--selectable", selectable);
    }
}
