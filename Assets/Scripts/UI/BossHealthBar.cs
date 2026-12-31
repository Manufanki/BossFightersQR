using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// The health of the boss as a bar. White slowly covers what a hit took away, then the bar
// shrinks to the new health. Both movements are transitions in BossFightStyle.uss.
public sealed class BossHealthBar : IDisposable
{
    // Milliseconds after a hit; longer than the transition of the white part.
    private const int ShrinkStart = 1000;

    private readonly VisualElement _fill;
    private readonly VisualElement _loss;
    private readonly List<IVisualElementScheduledItem> _steps = new List<IVisualElementScheduledItem>();
    private IVisualElementScheduledItem _shrink;
    private float _share;

    public BossHealthBar(VisualElement bar)
    {
        _fill = bar.Q("boss-health-fill");
        _loss = bar.Q("boss-health-loss");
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

    public void Dispose() => Stop();

    private void Apply(float share)
    {
        if (share >= _share)
        {
            _shrink?.Pause();
            Settle(share);
            return;
        }

        // Another hit during the animation makes the white part longer.
        _share = share;
        _loss.style.visibility = Visibility.Visible;
        _loss.style.left = Percent(share);
        _shrink?.Pause();
        _shrink = _fill.schedule.Execute(() =>
        {
            // The white part still covers the difference, so this cannot be seen.
            _fill.style.width = Percent(share);
            _loss.style.right = Percent(1 - share);
        }).StartingIn(ShrinkStart);
    }

    private void Settle(float share)
    {
        _share = share;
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
        _shrink?.Pause();
    }

    private static Length Percent(float share) => Length.Percent(share * 100);
}
