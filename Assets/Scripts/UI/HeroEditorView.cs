using System.Collections.Generic;
using UnityEngine.UIElements;

// Window to correct the health and tokens of one hero, for everything the app cannot know
// (items, special card texts).
public sealed class HeroEditorView : HudView
{
    private readonly VisualElement _popup;
    private readonly Label _title;
    private readonly StepperRow _health;
    private readonly Dictionary<StatusEffectType, StepperRow> _tokens = new Dictionary<StatusEffectType, StepperRow>();
    private Player _player;

    public HeroEditorView(VisualElement root, GameSession session, IFightControl control) : base(session, control)
    {
        _popup = root.Q("hero-editor-popup");
        _title = root.Q<Label>("hero-editor-title");
        Button closeButton = root.Q<Button>("close-hero-editor-button");

        VisualElement rows = root.Q("hero-editor-rows");
        rows.Clear();
        _health = new StepperRow(Texts.Get("Lebenspunkte"), StepHealth) { name = "health-stepper" };
        rows.Add(_health);
        foreach (StatusEffectType type in Player.TokenTypes)
        {
            _tokens[type] = new StepperRow(GameText.GetName(type), step => Control.Submit(FightMove.Correct(_player, type, _player.GetTokens(type) + step)))
            {
                name = $"{type.ToString().ToLowerInvariant()}-stepper"
            };
            rows.Add(_tokens[type]);
        }

        Bind(() => closeButton.clicked += Close, () => closeButton.clicked -= Close);
        foreach (Player player in session.Players)
            Bind(() => player.OnVitalsChanged += Refresh, () => player.OnVitalsChanged -= Refresh);
        Close();
    }

    public void Open(Player player)
    {
        // Everybody corrects their own heroes.
        if (!Control.Controls(player))
            return;

        _player = player;
        _title.text = $"{player.DisplayName}";
        Refresh(player);
        _popup.style.display = DisplayStyle.Flex;
    }

    private void Close() => _popup.style.display = DisplayStyle.None;

    // Stops at 1, so a slip of the finger never ends the fight. The skull button does that.
    private void StepHealth(int step)
    {
        if (_player.Health + step >= 1)
            Control.Submit(FightMove.Correct(_player, _player.Health + step));
    }

    private void Refresh(Player player)
    {
        if (player != _player)
            return;

        _health.ShowValue($"{player.Health} / {player.MaxHealth}");
        foreach (KeyValuePair<StatusEffectType, StepperRow> entry in _tokens)
            entry.Value.ShowValue(player.GetTokens(entry.Key).ToString());
    }
}
