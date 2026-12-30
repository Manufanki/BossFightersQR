using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The picture of one boss shield. A hit cracks it and counts its value down, the last one
// shatters it. How that looks is written in BossFightStyle.uss.
public sealed class ShieldBanner : IDisposable
{
    public const string CrackedClass = "shield--cracked";
    public const string ShatteredClass = "shield--shattered";
    public const string BrokenClass = "shield--broken";
    private const string HitClass = "shield--hit";
    private const string StruckClass = "shield--struck";
    private const string CountingClass = "shield-label--counting";

    // Milliseconds after the start of a hit.
    private const int CountStart = 180;
    private const int CountDuration = 400;
    private const int CountEnd = CountStart + CountDuration;
    private const int ShrinkStart = CountEnd + 750;
    private const int HitEnd = CountEnd + 700;
    private const int ShardCount = 4;

    private readonly VisualElement _shield;
    private readonly Label _value;
    private readonly Label _hit;
    private readonly List<VisualElement> _shards = new List<VisualElement>();
    private readonly List<IVisualElementScheduledItem> _steps = new List<IVisualElementScheduledItem>();
    private int _shown;

    public ShieldBanner(VisualElement shield, Label value)
    {
        _shield = shield;
        _value = value;
        _hit = shield.Q<Label>("shield-hit");
        for (int i = 1; i <= ShardCount; i++)
        {
            var shard = new VisualElement { pickingMode = PickingMode.Ignore };
            shard.AddToClassList("shield-shard");
            shard.AddToClassList($"shield-shard-{i}");
            shard.AddToClassList($"art-shield-shard-{i}");
            shield.Add(shard);
            _shards.Add(shard);
        }
    }

    // Shows an undamaged shield at once, or only its symbol if there is none.
    public void Reset(int value)
    {
        Stop();
        _shown = value;
        _value.text = value.ToString();
        _shield.RemoveFromClassList(CrackedClass);
        _shield.EnableInClassList(ShatteredClass, value <= 0);
        _shield.EnableInClassList(BrokenClass, value <= 0);
    }

    // Plays the way from the shown value to the new one, after a delay in milliseconds.
    // Returns whether this was a hit.
    public bool Change(int value, int delay)
    {
        int before = _shown;
        if (value == before)
            return false;
        if (value > before)
        {
            // A stronger shield keeps its cracks. A new one starts without.
            if (before <= 0)
                Reset(value);
            else
                Settle(value);
            return false;
        }

        Settle(before);
        _shown = value;
        Then(delay, () => Strike(before - value));
        Then(delay + 90, () => _shield.RemoveFromClassList(StruckClass));
        Then(delay + CountStart, () => _value.AddToClassList(CountingClass));
        int steps = Mathf.Min(before - value, 8);
        for (int i = 1; i <= steps; i++)
        {
            int number = Mathf.RoundToInt(Mathf.Lerp(before, value, (float)i / steps));
            Then(delay + CountStart + CountDuration * i / steps, () => _value.text = number.ToString());
        }
        Then(delay + CountEnd + 60, () => _value.RemoveFromClassList(CountingClass));
        Then(delay + HitEnd, () => _shield.RemoveFromClassList(HitClass));
        if (value <= 0)
        {
            Then(delay + CountEnd + 120, () => _shield.AddToClassList(ShatteredClass));
            Then(delay + ShrinkStart, () => _shield.AddToClassList(BrokenClass));
        }
        return true;
    }

    public void Dispose()
    {
        Stop();
        foreach (VisualElement shard in _shards)
            shard.RemoveFromHierarchy();
        _shards.Clear();
    }

    private void Strike(int damage)
    {
        _hit.text = $"-{damage}";
        _shield.AddToClassList(HitClass);
        _shield.AddToClassList(StruckClass);
        _shield.AddToClassList(CrackedClass);
    }

    // Ends a running animation and shows its result.
    private void Settle(int value)
    {
        bool wasHit = _steps.Count > 0;
        Stop();
        _shown = value;
        _value.text = value.ToString();
        if (wasHit)
            _shield.AddToClassList(CrackedClass);
        _shield.EnableInClassList(ShatteredClass, value <= 0);
        _shield.EnableInClassList(BrokenClass, value <= 0);
    }

    private void Then(int milliseconds, Action step) =>
        _steps.Add(_shield.schedule.Execute(step).StartingIn(milliseconds));

    private void Stop()
    {
        foreach (IVisualElementScheduledItem step in _steps)
            step.Pause();
        _steps.Clear();
        _shield.RemoveFromClassList(HitClass);
        _shield.RemoveFromClassList(StruckClass);
        _value.RemoveFromClassList(CountingClass);
    }
}
