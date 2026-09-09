using System;

// A queue step that executes an action (e.g. state change or calculation) and completes immediately.
public class ActionStep : IGameStep
{
    private readonly Action _action;

    public ActionStep(Action action)
    {
        _action = action;
    }

    public void Execute(GameManager gameManager)
    {
        _action?.Invoke();
        gameManager.CompleteCurrentStep();
    }
}
