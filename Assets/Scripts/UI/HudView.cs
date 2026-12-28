using System;
using System.Collections.Generic;

// One independent part of the HUD. Finds its elements in the loaded UI tree, listens to the
// GameSession, and undoes every subscription when disposed (UI reload or HUD disabled).
public abstract class HudView : IDisposable
{
    private readonly List<Action> _cleanups = new List<Action>();

    protected GameSession Session { get; }

    protected HudView(GameSession session)
    {
        Session = session;
    }

    // Runs subscribe now and unsubscribe on Dispose, so both always stay together.
    protected void Bind(Action subscribe, Action unsubscribe)
    {
        subscribe();
        _cleanups.Add(unsubscribe);
    }

    public void Dispose()
    {
        foreach (Action cleanup in _cleanups)
            cleanup();
        _cleanups.Clear();
    }
}
