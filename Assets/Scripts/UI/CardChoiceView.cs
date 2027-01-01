using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// Asks a hero to choose virtual cards, e.g. what they discard. The question itself is in GameDialogs.
public sealed class CardChoiceView : HudView
{
    private readonly VisualElement _popup;
    private readonly Label _title;
    private readonly Label _text;
    private readonly VisualElement _grid;
    private readonly Button _confirmButton;
    private readonly List<CardView> _tiles = new List<CardView>();
    private readonly List<int> _chosen = new List<int>();
    private CardSelection _selection;

    public CardChoiceView(VisualElement root, GameSession session, IFightControl control) : base(session, control)
    {
        _popup = root.Q("card-choice");
        _title = root.Q<Label>("card-choice-title");
        _text = root.Q<Label>("card-choice-text");
        _grid = root.Q("card-choice-cards");
        _confirmButton = root.Q<Button>("card-choice-confirm");
        BindClick(_confirmButton, Confirm);
        Bind(() => session.Dialogs.OnCardSelectionChanged += Refresh, () => session.Dialogs.OnCardSelectionChanged -= Refresh);
        // The same question stays open if somebody else takes over the hero.
        Action refreshOwner = () =>
        {
            if (MayDecide != (_selection != null))
                Refresh();
        };
        Bind(() => control.OnChanged += refreshOwner, () => control.OnChanged -= refreshOwner);
        Refresh();
    }

    // The cards of the others stay hidden.
    private void Refresh()
    {
        _selection = MayDecide ? Session.Dialogs.ActiveCardSelection : null;
        _chosen.Clear();
        _tiles.Clear();
        _grid.Clear();
        SetVisible(_popup, _selection != null);
        if (_selection == null)
            return;

        _title.text = $"{_selection.Player.DisplayName}: {_selection.Title}";
        _text.text = _selection.Text;
        for (int i = 0; i < _selection.Cards.Count; i++)
        {
            int index = i;
            var tile = new CardView(_selection.Cards[i], () => Toggle(index));
            _tiles.Add(tile);
            _grid.Add(tile);
        }
        ShowChoice();
    }

    private void Toggle(int index)
    {
        if (!_chosen.Remove(index))
        {
            // A single choice moves to the tapped card.
            if (_selection.Maximum == 1)
                _chosen.Clear();
            if (_chosen.Count < _selection.Maximum)
                _chosen.Add(index);
        }
        ShowChoice();
    }

    private void ShowChoice()
    {
        for (int i = 0; i < _tiles.Count; i++)
        {
            int position = _chosen.IndexOf(i);
            _tiles[i].SetSelected(position >= 0, position >= 0 && _selection.IsOrdered ? (position + 1).ToString() : null);
        }

        _confirmButton.SetEnabled(_selection.Accepts(_chosen));
        int missing = _selection.Minimum - _chosen.Count;
        _confirmButton.text = missing > 0 ? Texts.Format($"Noch {GameText.GetCards(missing)} wählen")
            : _chosen.Count == 0 ? Texts.Get("Weiter ohne Karte")
            : Texts.Format($"{GameText.GetCards(_chosen.Count)} bestätigen");
    }

    private void Confirm() => Control.Submit(new FightMove { action = FightAction.ChooseCards, cards = _chosen.ToArray() });
}
