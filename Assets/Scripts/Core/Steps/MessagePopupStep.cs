using System;

// A queue step that shows a title + text message popup and waits for the user to dismiss it.
public class MessagePopupStep : IGameStep
{
    public string Title { get; }
    private readonly Func<string> _createMessage;
    private readonly Action _onDismissed;

    // Whether players who want only necessary messages can do without this one, because the screen
    // shows the same. Asked when it is the turn of the step.
    public Func<bool> IsOptional { get; set; }

    public MessagePopupStep(string title, string message, Action onDismissed = null)
        : this(title, () => message, onDismissed) { }

    // The message is created when the popup opens, after all earlier steps took effect.
    public MessagePopupStep(string title, Func<string> createMessage, Action onDismissed = null)
    {
        Title = title;
        _createMessage = createMessage;
        _onDismissed = onDismissed;
    }

    public void Execute(GameSession session)
    {
        if (session.OnlyNecessaryMessages && IsOptional != null && IsOptional())
        {
            session.Log(_createMessage());
            OnDismissed();
            session.CompleteCurrentStep();
            return;
        }

        session.Dialogs.RequestMessage(Title, _createMessage());
    }

    public void OnDismissed()
    {
        _onDismissed?.Invoke();
    }
}
