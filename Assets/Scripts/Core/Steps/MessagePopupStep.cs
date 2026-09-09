using System;

// A queue step that shows a title + text message popup and waits for the user to dismiss it.
public class MessagePopupStep : IGameStep
{
    public string Title { get; }
    public string Message { get; }
    private readonly Action _onDismissed;

    public MessagePopupStep(string title, string message, Action onDismissed = null)
    {
        Title = title;
        Message = message;
        _onDismissed = onDismissed;
    }

    public void Execute(GameManager gameManager)
    {
        gameManager.Dialogs.RequestMessage(Title, Message);
    }

    public void OnDismissed()
    {
        _onDismissed?.Invoke();
    }
}
