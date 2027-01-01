using System;
using System.Collections.Generic;
using UnityEngine;

// The boss somebody is working on: saves it by itself and remembers the steps to undo. Changes
// that follow each other quickly, like typing, are one step.
public sealed class BossDraft : IDisposable
{
    private const float Pause = 0.4f;
    private const int MostSteps = 50;

    private readonly BossStore _store;
    private readonly BossPictures _pictures;
    private readonly List<string> _undo = new List<string>();
    private readonly List<string> _redo = new List<string>();
    private string _saved;
    private float _settleTime;

    public CustomBoss Boss { get; }
    public BossData Data => Boss.Data;
    public bool IsSaved { get; private set; } = true;
    public bool CanUndo => _undo.Count > 0 || !IsSaved;
    public bool CanRedo => _redo.Count > 0;

    // After every change, even while somebody is still typing.
    public event Action OnTouched;
    // Once the change is saved. Good for everything that takes longer, like the preview.
    public event Action OnSettled;
    // Every part of the boss is a new object now.
    public event Action OnReplaced;

    public BossDraft(BossStore store, BossPictures pictures, CustomBoss boss)
    {
        _store = store;
        _pictures = pictures;
        Boss = boss;
        _saved = boss.Write();
        pictures.Apply(boss);
    }

    // Call after changing the boss.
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
        string now = Boss.Write();
        if (now != _saved)
        {
            _undo.Add(_saved);
            if (_undo.Count > MostSteps)
                _undo.RemoveAt(0);
            _redo.Clear();
            Keep();
        }
        _pictures.Apply(Boss);
        OnSettled?.Invoke();
    }

    // Returns the name to remember the picture by.
    public string AddPicture(byte[] jpeg) => _store.AddPicture(Boss, jpeg);

    public void Undo() => Step(_undo, _redo);
    public void Redo() => Step(_redo, _undo);

    private void Step(List<string> from, List<string> to)
    {
        Settle();
        if (from.Count == 0)
            return;

        to.Add(_saved);
        Boss.ReadEarlier(from[from.Count - 1]);
        from.RemoveAt(from.Count - 1);
        Keep();
        _pictures.Apply(Boss);
        OnReplaced?.Invoke();
        OnSettled?.Invoke();
    }

    private void Keep()
    {
        _store.Save(Boss);
        _saved = Boss.Write();
    }

    // Pictures that were replaced are only needed to undo.
    public void Dispose()
    {
        Settle();
        _store.Tidy(Boss);
    }
}
