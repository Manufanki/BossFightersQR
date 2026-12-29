using System.Collections.Generic;
using System.Linq;

// A due boss trigger whose targets and values are already rolled: the popup text to show and
// the matching effects to apply once the players acknowledged it.
public sealed class PreparedBossTrigger
{
    private readonly IReadOnlyList<PreparedBossEffect> _effects;

    public string Message { get; }
    public string Summary { get; }

    public PreparedBossTrigger(string configuredText, IReadOnlyList<PreparedBossEffect> effects)
    {
        _effects = effects;
        Summary = effects.Count > 0 ? Join(effects) : "Es passiert nichts.";

        // A configured text cannot know what was rolled, so rolled results are added to it.
        Message = string.IsNullOrWhiteSpace(configuredText)
            ? Summary
            : string.Join("\n", new[] { configuredText }.Concat(effects.Where(e => e.IsRolled).Select(e => e.Description)));
    }

    public void Apply()
    {
        foreach (PreparedBossEffect effect in _effects)
            effect.Apply();
    }

    private static string Join(IEnumerable<PreparedBossEffect> effects) =>
        string.Join("\n", effects.Select(effect => effect.Description));
}
