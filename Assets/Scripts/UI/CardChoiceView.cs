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

    public CardChoiceView(VisualElement root, GameSession session) : base(session)
    {
        _popup = root.Q("card-choice");
        _title = root.Q<Label>("card-choice-title");
        _text = root.Q<Label>("card-choice-text");
        _grid = root.Q("card-choice-cards");
        _confirmButton = root.Q<Button>("card-choice-confirm");
        BindClick(_confirmButton, Confirm);
        Bind(() => session.Dialogs.OnCardSelectionChanged += Refresh, () => session.Dialogs.OnCardSelectionChanged -= Refresh);
        Refresh();
    }

    private void Refresh()
    {
        _selection = Session.Dialogs.ActiveCardSelection;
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
            _tiles[i].SetSelected(position >= 0, position < 0 ? null : _selection.IsOrdered ? (position + 1).ToString() : "✓");
        }

        _confirmButton.SetEnabled(_selection.Accepts(_chosen));
        int missing = _selection.Minimum - _chosen.Count;
        _confirmButton.text = missing > 0 ? $"Noch {GameText.GetCards(missing)} wählen"
            : _chosen.Count == 0 ? "Weiter ohne Karte"
            : $"{GameText.GetCards(_chosen.Count)} bestätigen";
    }

    private void Confirm() => Session.ChooseCards(_chosen.ToArray());
}
