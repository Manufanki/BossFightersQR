using System;
using System.Collections.Generic;

// Sequential FIFO execution queue for all blocking game interactions (message popups,
// target selections, and trigger reactions). Guarantees popups and user selections
// resolve strictly one by one without race conditions or mode tracking.
public class GameStepQueue
{
    private readonly Queue<IGameStep> _steps = new Queue<IGameStep>();
    private readonly GameManager _gameManager;

    public IGameStep CurrentStep { get; private set; }
    public bool IsClosed { get; private set; }
    public bool IsBusy => CurrentStep != null || _steps.Count > 0;

    public event Action OnStepCompleted;
    public event Action OnQueueEmptied;

    public GameStepQueue(GameManager gameManager)
    {
        _gameManager = gameManager;
    }

    public void Enqueue(IGameStep step)
    {
        if (step == null || IsClosed)
            return;

        _steps.Enqueue(step);

        if (CurrentStep == null)
            Advance();
    }

    public void CompleteCurrentStep()
    {
        CurrentStep = null;
        OnStepCompleted?.Invoke();
        Advance();
    }

    private void Advance()
    {
        if (_steps.Count > 0)
        {
            CurrentStep = _steps.Dequeue();
            CurrentStep.Execute(_gameManager);
        }
        else
        {
            OnQueueEmptied?.Invoke();
        }
    }

    // Drops all pending steps and ignores new ones: nothing may resolve after the fight ended.
    public void Close()
    {
        IsClosed = true;
        Clear();
    }

    public void Clear()
    {
        CurrentStep = null;
        _steps.Clear();
    }
}
