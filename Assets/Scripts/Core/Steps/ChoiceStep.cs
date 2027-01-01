using System;
using System.Collections.Generic;
using System.Linq;

// One answer the players can tap.
public readonly struct ChoiceOption
{
    public readonly string Text;
    public readonly Action OnChosen;

    public ChoiceOption(string text, Action onChosen = null)
    {
        Text = text;
        OnChosen = onChosen;
    }
}

// A queue step that asks a question and waits until the players tap one of the answers.
public class ChoiceStep : IGameStep
{
    private readonly string _title;
    private readonly Func<string> _createMessage;
    private readonly IReadOnlyList<ChoiceOption> _options;
    private readonly Func<bool> _isNeeded;
    private readonly Action _otherwise;

    public BossSymbol Symbol { get; set; }

    // The hero whose player answers, or null if everybody may.
    public Player Hero { get; set; }
    public Question Question { get; set; }

    // If the question is no longer needed once it is its turn, otherwise runs instead.
    public ChoiceStep(string title, Func<string> createMessage, IReadOnlyList<ChoiceOption> options,
        Func<bool> isNeeded = null, Action otherwise = null)
    {
        _title = title;
        _createMessage = createMessage;
        _options = options;
        _isNeeded = isNeeded;
        _otherwise = otherwise;
    }

    public void Execute(GameSession session)
    {
        if (_isNeeded == null || _isNeeded())
        {
            session.Dialogs.RequestChoice(_title, _createMessage(), _options.Select(option => option.Text).ToArray(), Symbol, Hero, Question);
            return;
        }

        _otherwise?.Invoke();
        session.CompleteCurrentStep();
    }

    public void Choose(int index) => _options[index].OnChosen?.Invoke();
}
