using System;
using System.Collections.Generic;
using UnityEngine;

// The piece somebody is working on: saves it by itself and remembers the steps to undo. Changes
// that follow each other quickly, like typing, are one step.
public abstract class EditorDraft : IDisposable
{
    private const float Pause = 0.4f;
    private const int MostSteps = 50;

    private readonly List<string> _undo = new List<string>();
    private readonly List<string> _redo = new List<string>();
    private string _saved;
    private float _settleTime;

    public bool IsSaved { get; private set; } = true;
    public bool CanUndo => _undo.Count > 0 || !IsSaved;
    public bool CanRedo => _redo.Count > 0;

    // After every change, even while somebody is still typing.
    public event Action OnTouched;
    // Once the change is saved. Good for everything that takes longer, like the preview.
    public event Action OnSettled;
    // Every part is a new object now.
    public event Action OnReplaced;

    protected abstract string Write();
    // Goes back to an earlier text.
    protected abstract void Read(string text);
    protected abstract void Save();
    protected abstract void ApplyPictures();
    // Pictures that were replaced are only needed to undo.
    protected abstract void Tidy();

    // At the end of every constructor.
    protected void Begin()
    {
        _saved = Write();
        ApplyPictures();
    }

    // Call after every change.
    public void Touch()
    {
        IsSaved = false;
        _settleTime = Time.realtimeSinceStartup + Pause;
        OnTouched?.Invoke();
    }

    public void Update()
    {
        if (!IsSaved && Time.realtimeSinceStartup >= _settleTime)
            Settle();
    }

    public void Settle()
    {
        if (IsSaved)
            return;

        IsSaved = true;
        string now = Write();
        if (now != _saved)
        {
            _undo.Add(_saved);
            if (_undo.Count > MostSteps)
                _undo.RemoveAt(0);
            _redo.Clear();
            Keep();
        }
        ApplyPictures();
        OnSettled?.Invoke();
    }

    public void Undo() => Step(_undo, _redo);
    public void Redo() => Step(_redo, _undo);

    private void Step(List<string> from, List<string> to)
    {
        Settle();
        if (from.Count == 0)
            return;

        to.Add(_saved);
        Read(from[from.Count - 1]);
        from.RemoveAt(from.Count - 1);
        Keep();
        ApplyPictures();
        OnReplaced?.Invoke();
        OnSettled?.Invoke();
    }

    private void Keep()
    {
        Save();
        _saved = Write();
    }

    public void Dispose()
    {
        Settle();
        Tidy();
    }
}
