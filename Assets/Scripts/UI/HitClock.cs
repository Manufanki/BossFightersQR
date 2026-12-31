using UnityEngine;

// Tells the views when a running attack animation reaches the boss, so that shields and health
// react to the hit and not to the start of the animation.
public sealed class HitClock
{
    private float _impact;

    // Hits never overtake each other.
    public void Expect(int milliseconds) =>
        _impact = Mathf.Max(_impact, Time.realtimeSinceStartup + milliseconds / 1000f);

    // Milliseconds until the hit, 0 if no attack is on its way.
    public int Delay => Mathf.RoundToInt(Mathf.Max(0, _impact - Time.realtimeSinceStartup) * 1000);
}
