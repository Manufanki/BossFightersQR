using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Runtime-built UI panel for one player: boss attack value, health and tokens, one dot per remaining action, and
// a clickable state used to pick the target of a card effect.
public class PlayerPanelView
{
    private readonly Label _attackValue;
    private readonly Button _vitals;
    private readonly VisualElement _actionRow;
    private readonly List<VisualElement> _actionDots = new List<VisualElement>();

    public Player Player { get; }
    public VisualElement Root { get; }
    public event Action<Player> OnClicked;
    public event Action<Player> OnVitalsClicked;

    public PlayerPanelView(Player player)
    {
        Player = player;

        Root = new VisualElement();
        Root.AddToClassList("player-panel");
        Root.RegisterCallback<ClickEvent>(_ => OnClicked?.Invoke(player));

        var header = new Label($"{player.DisplayName}  {player.HeroType} {player.ClassType}");
        header.AddToClassList("player-panel-header");
        Root.Add(header);

        // Test scenes may use players without a hero.
        if (player.HeroType != HeroType.All)
        {
            var portrait = new VisualElement { pickingMode = PickingMode.Ignore };
            portrait.AddToClassList("player-panel-portrait");
            portrait.AddToClassList(HeroCatalog.GetArtClass(player.HeroType));
            Root.Add(portrait);
        }

        var attackDisplay = new VisualElement();
        attackDisplay.AddToClassList("attack-display");
        var attackCaption = new Label("Boss Attack");
        attackCaption.AddToClassList("attack-caption");
        attackDisplay.Add(attackCaption);
        _attackValue = new Label("0");
        _attackValue.AddToClassList("attack-value");
        attackDisplay.Add(_attackValue);
        Root.Add(attackDisplay);

        _vitals = new Button(() => OnVitalsClicked?.Invoke(player)) { name = "hero-vitals" };
        _vitals.AddToClassList("hero-vitals");
        // The panel itself must not react to a click on the button.
        _vitals.RegisterCallback<ClickEvent>(click => click.StopPropagation());
        Root.Add(_vitals);

        _actionRow = new VisualElement();
        _actionRow.AddToClassList("action-row");
        Root.Add(_actionRow);
    }

    public void ShowAttack(PlannedBossAttack attack)
    {
        if (attack == null)
            _attackValue.text = "0";
        else if (attack.StatusEffect == StatusEffectType.None)
            _attackValue.text = attack.Damage.ToString();
        else
            _attackValue.text = $"{attack.Damage} + {attack.StatusEffect}";
    }

    public void ShowVitals(Player player)
    {
        IEnumerable<string> tokens = Player.TokenTypes.Where(type => player.GetTokens(type) > 0)
            .Select(type => $"{type} {player.GetTokens(type)}");
        _vitals.text = string.Join("\n", tokens.Prepend($"HP {player.Health} / {player.MaxHealth}"));
    }

    public void SetVitalsVisible(bool visible) =>
        _vitals.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

    // Extra actions can exceed the regular budget, so dots are added as needed.
    public void ShowActions(Player player)
    {
        while (_actionDots.Count < player.ActionsRemaining)
        {
            var dot = new VisualElement();
            dot.AddToClassList("action-indicator");
            _actionDots.Add(dot);
            _actionRow.Add(dot);
        }

        for (int i = 0; i < _actionDots.Count; i++)
            _actionDots[i].style.display = i < player.ActionsRemaining ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void SetSelectable(bool selectable)
    {
        Root.EnableInClassList("player-panel--selectable", selectable);
        // While a target is chosen, the whole panel counts as the target.
        _vitals.pickingMode = selectable ? PickingMode.Ignore : PickingMode.Position;
    }

    public void SetActive(bool isActive)
    {
        Root.EnableInClassList("player-panel--active", isActive);
    }
}
