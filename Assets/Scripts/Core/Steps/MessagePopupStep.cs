using System;

// A queue step that shows a title + text message popup and waits for the user to dismiss it.
public class MessagePopupStep : IGameStep
{
    public string Title { get; }
    private readonly Func<string> _createMessage;
    private readonly Action _onDismissed;

    public MessagePopupStep(string title, string message, Action onDismissed = null)
        : this(title, () => message, onDismissed) { }

    // The message is created when the popup opens, after all earlier steps took effect.
    public MessagePopupStep(string title, Func<string> createMessage, Action onDismissed = null)
    {
        Title = title;
        _createMessage = createMessage;
        _onDismissed = onDismissed;
    }

    public void Execute(GameManager gameManager)
    {
        gameManager.Dialogs.RequestMessage(Title, _createMessage());
    }

    public void OnDismissed()
    {
        _onDismissed?.Invoke();
    }
}
