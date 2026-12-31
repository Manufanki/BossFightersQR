using System;
using System.Collections.Generic;

// A queue step that waits until a hero has chosen some of the shown cards. The selection is made
// when it is the turn of the step; null if there is nothing left to choose.
public class CardSelectionStep : IGameStep
{
    private readonly Func<CardSelection> _create;
    private CardSelection _selection;

    public CardSelectionStep(Func<CardSelection> create)
    {
        _create = create;
    }

    public void Execute(GameSession session)
    {
        _selection = _create();
        if (_selection == null || _selection.Cards.Count == 0 || _selection.Maximum <= 0)
        {
            session.CompleteCurrentStep();
            return;
        }

        session.Dialogs.BeginCardSelection(_selection);
    }

    public bool TryChoose(IReadOnlyList<int> chosen)
    {
        if (!_selection.Accepts(chosen))
            return false;

        _selection.OnChosen(chosen);
        return true;
    }
}
