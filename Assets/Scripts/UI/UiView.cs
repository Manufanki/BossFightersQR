using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// One independent part of the user interface. Finds its elements in the loaded UI tree and
// undoes every subscription when disposed (UI reload or owner disabled).
public abstract class UiView : IDisposable
{
    private readonly List<Action> _cleanups = new List<Action>();

    // Runs subscribe now and unsubscribe on Dispose, so both always stay together.
    protected void Bind(Action subscribe, Action unsubscribe)
    {
        subscribe();
        _cleanups.Add(unsubscribe);
    }

    protected void BindClick(Button button, Action onClick) =>
        Bind(() => button.clicked += onClick, () => button.clicked -= onClick);

    protected static void SetVisible(VisualElement element, bool visible) =>
        element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

    public void Dispose()
    {
        foreach (Action cleanup in _cleanups)
            cleanup();
        _cleanups.Clear();
    }
}
