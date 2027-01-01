using System;
using System.Collections.Generic;
using System.Linq;

// A due boss trigger whose targets and values are already rolled: the popup text to show and
// the matching effects to apply once the players acknowledged it.
public sealed class PreparedBossTrigger
{
    private readonly IReadOnlyList<PreparedBossEffect> _effects;
    private readonly Action<Player> _protect;

    public string Message { get; }
    public string Summary { get; }

    public PreparedBossTrigger(string configuredText, IReadOnlyList<PreparedBossEffect> effects, Action<Player> protect = null,
        bool showEffects = false)
    {
        _protect = protect;
        _effects = effects;
        // Changes the players need not know about have no description.
        List<PreparedBossEffect> described = effects.Where(effect => !string.IsNullOrEmpty(effect.Description)).ToList();
        Summary = described.Count > 0 ? Join(described) : Texts.Get("Es passiert nichts.");

        // A configured text cannot know what was rolled, so rolled results are added to it.
        Message = string.IsNullOrWhiteSpace(configuredText)
            ? Summary
            : string.Join("\n", new[] { configuredText }.Concat(described.Where(e => e.IsRolled || showEffects).Select(e => e.Description)));
    }

    public IEnumerable<Player> Targets => _effects.SelectMany(effect => effect.Targets).Distinct();

    // The ability no longer affects this hero.
    public void Protect(Player player) => _protect?.Invoke(player);

    public void Apply()
    {
        foreach (PreparedBossEffect effect in _effects)
            effect.Apply();
    }

    private static string Join(IEnumerable<PreparedBossEffect> effects) =>
        string.Join("\n", effects.Select(effect => effect.Description));
}
