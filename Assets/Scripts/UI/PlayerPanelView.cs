using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// One hero at the edge of the screen: portrait with a gem per remaining action and the health, on
// one side the attack planned against them and on the other side the status token it brings. The
// cards beside them show how many they have in their hand. USS turns the
// whole panel towards the player on that seat.
public class PlayerPanelView
{
    private readonly VisualElement _attack;
    private readonly Label _attackValue;
    private readonly VisualElement _status;
    private readonly Label _statusValue;
    private readonly VisualElement _statusIcon;
    private readonly VisualElement _gemRow;
    private readonly Button _vitals;
    private readonly Label _healthLabel;
    private readonly HealthBar _healthBar;
    private readonly VisualElement _numbers;
    private readonly Button _hand;
    private readonly Label _handCount;
    private readonly VisualElement _tokens;
    private readonly List<VisualElement> _gems = new List<VisualElement>();
    private string _statusArt;
    private int _shownHealth;
    private int _shownMaxHealth;

    public Player Player { get; }

    // Seats 2 and 5 are in the middle of the left and the right side.
    public bool IsAtBanner { get; }
    public VisualElement Root { get; }
    public event Action<Player> OnClicked;
    public event Action<Player> OnVitalsClicked;
    public event Action<Player> OnHandClicked;

    public PlayerPanelView(Player player, int seat)
    {
        Player = player;
        IsAtBanner = seat == 2 || seat == 5;

        Root = new VisualElement { name = "hero" };
        Root.AddToClassList("hero");
        Root.AddToClassList($"hero-seat-{seat}");
        Root.RegisterCallback<ClickEvent>(_ => OnClicked?.Invoke(player));

        _attack = AddValue("hero-attack", out _attackValue, out VisualElement claw);
        claw.AddToClassList("art-claw");

        VisualElement portrait = Add(Root, "hero-portrait");
        VisualElement picture = Add(portrait, "hero-picture");
        // Test scenes may use players without a hero.
        if (player.HeroType != HeroType.All)
            picture.AddToClassList(HeroCatalog.GetArtClass(player.HeroType));
        _gemRow = Add(portrait, "hero-gems");

        _vitals = new Button(() => OnVitalsClicked?.Invoke(player)) { name = "hero-vitals" };
        _vitals.AddToClassList("hero-vitals");
        // The panel itself must not react to a click on the button.
        _vitals.RegisterCallback<ClickEvent>(click => click.StopPropagation());
        portrait.Add(_vitals);
        foreach (string part in new[] { "health-bar-fill", "health-bar-loss" })
            Add(_vitals, part).pickingMode = PickingMode.Ignore;
        _healthLabel = new Label { name = "hero-health-label", pickingMode = PickingMode.Ignore };
        _healthLabel.AddToClassList("hero-health-label");
        _vitals.Add(_healthLabel);
        _healthBar = new HealthBar(_vitals);

        _tokens = Add(Root, "hero-tokens");
        _tokens.name = "hero-tokens";
        _tokens.pickingMode = PickingMode.Ignore;

        _status = AddValue("hero-status", out _statusValue, out _statusIcon);

        _hand = new Button(() => OnHandClicked?.Invoke(player)) { name = "hero-hand" };
        _hand.AddToClassList("hero-hand");
        _hand.RegisterCallback<ClickEvent>(click => click.StopPropagation());
        Add(_hand, "hero-hand-icon").pickingMode = PickingMode.Ignore;
        _handCount = new Label { pickingMode = PickingMode.Ignore };
        _handCount.AddToClassList("hero-hand-count");
        _hand.Add(_handCount);
        Root.Add(_hand);

        var name = new Label(player.DisplayName);
        name.AddToClassList("hero-name");
        Root.Add(name);

        _numbers = Add(Root, "hero-numbers");
        _numbers.name = "hero-numbers";
        _numbers.pickingMode = PickingMode.Ignore;
    }

    // Null hides the attack, and so does one without any damage left. Both fade, so nothing moves.
    // With hidesEffect, the players see that every attack may bring something, but not what.
    public void ShowAttack(PlannedBossAttack attack, bool hidesEffect = false)
    {
        _attack.EnableInClassList("hero-value--hidden", attack == null || attack.Damage <= 0);
        // A number that fades out stays readable.
        if (attack != null)
            _attackValue.text = attack.Damage.ToString();

        bool hasStatus = attack != null && attack.StatusEffect != StatusEffectType.None;
        bool showsStatus = hasStatus && !hidesEffect;
        _status.EnableInClassList("hero-value--hidden", attack == null || attack.Damage <= 0 || !hasStatus && !hidesEffect);
        _statusValue.text = hidesEffect ? "?" : attack?.StatusTokens.ToString() ?? string.Empty;
        if (_statusArt != null)
            _statusIcon.RemoveFromClassList(_statusArt);
        _statusArt = showsStatus ? HeroCatalog.GetArtClass(attack.StatusEffect) : null;
        if (_statusArt != null)
            _statusIcon.AddToClassList(_statusArt);
    }

    public void ShowVitals(Player player)
    {
        _healthLabel.text = $"{player.Health} / {player.MaxHealth}";
        float share = (float)player.Health / player.MaxHealth;
        // Another starting health is no damage, and the first values are none either.
        if (player.MaxHealth != _shownMaxHealth)
        {
            _healthBar.Reset(share);
        }
        else if (player.Health != _shownHealth)
        {
            ChangeNumber.Show(_numbers, player.Health - _shownHealth);
            _healthBar.Change(share);
        }
        _shownHealth = player.Health;
        _shownMaxHealth = player.MaxHealth;

        _tokens.Clear();
        foreach (StatusEffectType type in Player.TokenTypes)
            AddToken(type, player.GetTokens(type));
        AddToken(StatusEffectType.Curse, player.HiddenCurses + player.Curses.Count);
    }

    // The picture of a status token above the portrait, with the number of tokens on it.
    private void AddToken(StatusEffectType type, int count)
    {
        if (count <= 0)
            return;

        VisualElement token = Add(_tokens, "hero-token");
        token.pickingMode = PickingMode.Ignore;
        token.AddToClassList(HeroCatalog.GetArtClass(type));
        var number = new Label(count.ToString()) { pickingMode = PickingMode.Ignore };
        number.AddToClassList("hero-token-number");
        token.Add(number);
    }

    public bool HasTokens => _tokens.childCount > 0 && _tokens.style.display != DisplayStyle.None;

    public void SetVitalsVisible(bool visible) =>
        _vitals.style.display = _tokens.style.display = _numbers.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

    // Null if nobody knows how many cards the hero has.
    public void ShowHandCount(int? cards)
    {
        _handCount.text = cards?.ToString();
        _hand.style.display = cards.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void StopAnimations()
    {
        _healthBar.Dispose();
        _numbers.Clear();
    }

    // Extra actions can exceed the regular budget, so gems are added as needed.
    public void ShowActions(Player player)
    {
        while (_gems.Count < player.ActionsRemaining)
        {
            VisualElement gem = Add(_gemRow, "hero-gem");
            gem.AddToClassList("art-gem");
            _gems.Add(gem);
        }

        for (int i = 0; i < _gems.Count; i++)
            _gems[i].style.display = i < player.ActionsRemaining ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void SetSelectable(bool selectable)
    {
        Root.EnableInClassList("hero--selectable", selectable);
        // While a target is chosen, the whole panel counts as the target.
        _vitals.pickingMode = selectable ? PickingMode.Ignore : PickingMode.Position;
    }

    public void SetActive(bool isActive) => Root.EnableInClassList("hero--active", isActive);

    // A number above its icon.
    private VisualElement AddValue(string ussClass, out Label value, out VisualElement icon)
    {
        VisualElement group = Add(Root, "hero-value");
        group.AddToClassList(ussClass);
        value = new Label();
        value.AddToClassList("hero-value-number");
        group.Add(value);
        icon = Add(group, "hero-value-icon");
        return group;
    }

    private static VisualElement Add(VisualElement parent, string ussClass)
    {
        var element = new VisualElement();
        element.AddToClassList(ussClass);
        parent.Add(element);
        return element;
    }
}
