using System;

// A due boss trigger whose targets and values are already rolled: the popup text to show and
// the matching effects to apply once the players acknowledged it.
public class PreparedBossTrigger
{
    private readonly Action _apply;

    public string Message { get; }
    public string Summary { get; }

    public PreparedBossTrigger(string message, string summary, Action apply)
    {
        Message = message;
        Summary = summary;
        _apply = apply;
    }

    public void Apply() => _apply();
}
