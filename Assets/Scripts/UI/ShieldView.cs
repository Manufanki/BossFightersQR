using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The three shields, which appear with the plan of the boss: their value, their mark, whether a matching attack was played this round, and
// the shield selection for Shield Strike.
public sealed class ShieldView : HudView
{
    // If one attack hits several shields, they react one after another.
    private const float SecondsBetweenHits = 0.45f;

    // New shields arrive one after another. The movement itself is written in BossFightStyle.uss.
    public const string AbsentClass = "shield--absent";
    private const string ArrivingClass = "shield--arriving";
    private const int ArrivalInterval = 150;
    private const int ArrivalDuration = 600;

    private readonly HitClock _hits;
    private float _nextHit;
    private readonly List<IVisualElementScheduledItem> _arrivals = new List<IVisualElementScheduledItem>();
    private bool _areShown;
    private readonly Dictionary<ShieldType, VisualElement> _icons = new Dictionary<ShieldType, VisualElement>();
    private readonly Dictionary<ShieldType, ShieldBanner> _banners = new Dictionary<ShieldType, ShieldBanner>();
    private readonly Dictionary<ShieldType, VisualElement> _marks = new Dictionary<ShieldType, VisualElement>();

    public ShieldView(VisualElement root, GameSession session, IFightControl control, HitClock hits) : base(session, control)
    {
        _hits = hits;
        foreach (ShieldType type in ShieldSet.AllTypes)
        {
            string prefix = type.ToString().ToLowerInvariant();
            VisualElement icon = root.Q<VisualElement>($"{prefix}-shield-icon");
            _icons[type] = icon;
            var banner = new ShieldBanner(icon, root.Q<Label>($"{prefix}-shield-label"));
            _banners[type] = banner;
            Bind(() => banner.Reset(session.Boss.GetShield(type)), banner.Dispose);

            _marks[type] = new VisualElement { name = "shield-mark", pickingMode = PickingMode.Ignore };
            icon.Add(_marks[type]);
            ShowMark(type, session.Boss.GetShieldMark(type));
            Bind(() => { }, _marks[type].RemoveFromHierarchy);

            EventCallback<ClickEvent> onClick = _ => ChooseShield(type);
            Bind(() => icon.RegisterCallback(onClick), () => icon.UnregisterCallback(onClick));
        }

        Bind(() => session.Boss.OnShieldChanged += ShowValue, () => session.Boss.OnShieldChanged -= ShowValue);
        Bind(() => session.Boss.OnShieldsRefilled += ShowNewShields, () => session.Boss.OnShieldsRefilled -= ShowNewShields);
        Bind(() => session.Boss.OnShieldMarkChanged += ShowMark, () => session.Boss.OnShieldMarkChanged -= ShowMark);
        Bind(() => session.OnAttackEffectExecuted += HandleAttack, () => session.OnAttackEffectExecuted -= HandleAttack);
        Bind(() => session.OnPhaseChanged += HandlePhaseChanged, () => session.OnPhaseChanged -= HandlePhaseChanged);
        Bind(() => session.Dialogs.OnShieldSelectionChanged += SetSelectable, () => session.Dialogs.OnShieldSelectionChanged -= SetSelectable);
        Bind(() => session.OnPlanVisibilityChanged += ShowPlan, () => session.OnPlanVisibilityChanged -= ShowPlan);
        Bind(() => { }, StopArrival);
        _areShown = session.IsPlanVisible;
        FinishArrival();
        ShowPlayedAttacks();
        SetSelectable(session.Dialogs.IsSelectingShield);
    }

    private void ChooseShield(ShieldType type)
    {
        if (Session.Dialogs.IsSelectingShield)
            Control.Submit(FightMove.Of(FightAction.ChooseShield, (int)type));
    }

    // The shields come and go with the plan of the boss.
    private void ShowPlan()
    {
        if (_areShown == Session.IsPlanVisible)
            return;

        _areShown = Session.IsPlanVisible;
        StopArrival();
        int delay = 0;
        foreach (VisualElement icon in _icons.Values)
        {
            icon.AddToClassList(ArrivingClass);
            if (!_areShown)
            {
                icon.AddToClassList(AbsentClass);
                continue;
            }
            _arrivals.Add(icon.schedule.Execute(() => icon.RemoveFromClassList(AbsentClass)).StartingIn(delay));
            delay += ArrivalInterval;
        }
        _arrivals.Add(_icons[ShieldType.Melee].schedule.Execute(FinishArrival).StartingIn(delay + ArrivalDuration));
    }

    private void FinishArrival()
    {
        foreach (VisualElement icon in _icons.Values)
        {
            icon.RemoveFromClassList(ArrivingClass);
            icon.EnableInClassList(AbsentClass, !_areShown);
        }
    }

    private void StopArrival()
    {
        foreach (IVisualElementScheduledItem arrival in _arrivals)
            arrival.Pause();
        _arrivals.Clear();
    }

    private void ShowValue(ShieldType type, int value)
    {
        float delay = Mathf.Max(_hits.Delay / 1000f, _nextHit - Time.realtimeSinceStartup);
        if (_banners[type].Change(value, Mathf.RoundToInt(delay * 1000)))
            _nextHit = Time.realtimeSinceStartup + delay + SecondsBetweenHits;
    }

    // Refilling is not a hit, even if the new value is lower than the old one.
    private void ShowNewShields()
    {
        _nextHit = 0;
        foreach (KeyValuePair<ShieldType, ShieldBanner> entry in _banners)
            entry.Value.Reset(Session.Boss.GetShield(entry.Key));
    }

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
            icon.EnableInClassList("shield--selectable", selectable && MayDecide);
    }
}
