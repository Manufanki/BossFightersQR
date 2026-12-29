using System;
using System.Collections.Generic;

// Sequential FIFO execution queue for all blocking game interactions (message popups,
// target selections, and trigger reactions). Guarantees popups and user selections
// resolve strictly one by one without race conditions or mode tracking.
public class GameStepQueue
{
    private readonly List<IGameStep> _steps = new List<IGameStep>();
    private int _nextInsertIndex;
    private readonly GameSession _session;

    public IGameStep CurrentStep { get; private set; }
    public bool IsClosed { get; private set; }
    public bool IsBusy => CurrentStep != null || _steps.Count > 0;

    public event Action OnStepCompleted;
    public event Action OnQueueEmptied;

    public GameStepQueue(GameSession session)
    {
        _session = session;
    }

    public void Enqueue(IGameStep step)
    {
        if (step == null || IsClosed)
            return;

        _steps.Add(step);

        if (CurrentStep == null)
            Advance();
    }

    // Runs the step before everything that is already waiting. Several steps inserted by the
    // same step keep their order.
    public void EnqueueNext(IGameStep step)
    {
        if (step == null || IsClosed)
            return;

        _steps.Insert(_nextInsertIndex++, step);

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
        _nextInsertIndex = 0;
        if (_steps.Count > 0)
        {
            CurrentStep = _steps[0];
            _steps.RemoveAt(0);
            CurrentStep.Execute(_session);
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
        _nextInsertIndex = 0;
    }
}
