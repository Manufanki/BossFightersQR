using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// The health of the boss or a hero as a bar. White slowly covers what a hit took away, then the
// bar shrinks to the new health. Healing waits for its number and then lets the bar grow. All
// movements are transitions in BossFightStyle.uss.
public sealed class HealthBar : IDisposable
{
    // Milliseconds after a hit; longer than the transition of the white part.
    private const int ShrinkStart = 1000;

    // Milliseconds after the healing, when its number has appeared.
    private const int GrowStart = 500;
    private const string GrowingClass = "health-bar-fill--growing";

    private readonly VisualElement _fill;
    private readonly VisualElement _loss;
    private readonly List<IVisualElementScheduledItem> _steps = new List<IVisualElementScheduledItem>();
    private IVisualElementScheduledItem _movement;
    private float _share;

    public HealthBar(VisualElement bar)
    {
        _fill = bar.Q(className: "health-bar-fill");
        _loss = bar.Q(className: "health-bar-loss");
    }

    // Shows the share of the full health, from 0 to 1, without an animation.
    public void Reset(float share)
    {
        Stop();
        Settle(share);
    }

    // Moves to the new share after a delay in milliseconds and then calls onShown.
    public void Change(float share, int delay, Action onShown)
    {
        _steps.RemoveAll(step => !step.isActive);
        _steps.Add(_fill.schedule.Execute(() =>
        {
            Apply(share);
            onShown();
        }).StartingIn(delay));
    }

    public void Change(float share) => Apply(share);

    public void Dispose() => Stop();

    private void Apply(float share)
    {
        if (share > _share)
        {
            Grow(share);
            return;
        }
        if (share == _share)
            return;

        // The white part starts at the health before the hit, even if the bar still grows.
        if (_fill.ClassListContains(GrowingClass))
        {
            _movement?.Pause();
            Settle(_share);
        }

        // Another hit during the animation makes the white part longer.
        _share = share;
        _loss.style.visibility = Visibility.Visible;
        _loss.style.left = Percent(share);
        _movement?.Pause();
        _movement = _fill.schedule.Execute(() =>
        {
            // The white part still covers the difference, so this cannot be seen.
            _fill.style.width = Percent(share);
            _loss.style.right = Percent(1 - share);
        }).StartingIn(ShrinkStart);
    }

    private void Grow(float share)
    {
        _movement?.Pause();
        Settle(_share);
        _share = share;
        _fill.AddToClassList(GrowingClass);
        _movement = _fill.schedule.Execute(() => _fill.style.width = Percent(share)).StartingIn(GrowStart);
        _loss.style.left = Percent(share);
        _loss.style.right = Percent(1 - share);
    }

    private void Settle(float share)
    {
        _share = share;
        _fill.RemoveFromClassList(GrowingClass);
        _fill.style.width = Percent(share);
        _loss.style.visibility = Visibility.Hidden;
        _loss.style.left = Percent(share);
        _loss.style.right = Percent(1 - share);
    }

    private void Stop()
    {
        foreach (IVisualElementScheduledItem step in _steps)
            step.Pause();
        _steps.Clear();
        _movement?.Pause();
    }

    private static Length Percent(float share) => Length.Percent(share * 100);
}
