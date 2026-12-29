using System;

// A boss effect with all targets and values rolled: what the players read and what happens
// once they acknowledge it.
public sealed class PreparedBossEffect
{
    private readonly Action _apply;

    public string Description { get; }

    // True if the description must be shown even next to a configured popup text, because it
    // contains a rolled result or a change the app makes to the heroes.
    public bool IsRolled { get; }

    public PreparedBossEffect(string description, bool isRolled = false, Action apply = null)
    {
        Description = description;
        IsRolled = isRolled;
        _apply = apply;
    }

    public void Apply() => _apply?.Invoke();
}
