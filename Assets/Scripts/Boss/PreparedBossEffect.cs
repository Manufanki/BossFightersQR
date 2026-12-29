using System;

// A boss effect with all targets and values rolled: what the players read and what happens
// once they acknowledge it. Effects on heroes have nothing to apply, since hero HP and
// tokens are tracked on the physical counters.
public sealed class PreparedBossEffect
{
    private readonly Action _apply;

    public string Description { get; }

    // True if the description contains a rolled result the players could not know otherwise.
    public bool IsRolled { get; }

    public PreparedBossEffect(string description, bool isRolled = false, Action apply = null)
    {
        Description = description;
        IsRolled = isRolled;
        _apply = apply;
    }

    public void Apply() => _apply?.Invoke();
}
