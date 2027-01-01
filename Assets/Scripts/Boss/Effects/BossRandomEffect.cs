using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One possible outcome.
[Serializable]
public class BossRandomOutcome
{
    [Min(1)] public int weight = 1;
    [SerializeReference] public List<BossEffect> effects = new List<BossEffect>();
}

// One of the outcomes happens.
[Serializable]
public class BossRandomEffect : BossEffect
{
    public List<BossRandomOutcome> outcomes = new List<BossRandomOutcome>();

    public override IEnumerable<BossEffect> Children => outcomes.SelectMany(outcome => outcome.effects);

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        if (outcomes.Count == 0)
            return new PreparedBossEffect(Texts.Get("Es passiert nichts."), true);

        PreparedBossEffect[] effects = Draw(context.Random).effects.Where(effect => effect != null)
            .Select(effect => effect.Prepare(context)).ToArray();
        return new PreparedBossEffect(
            effects.Length > 0 ? string.Join("\n", effects.Select(effect => effect.Description)) : Texts.Get("Es passiert nichts."), true,
            () =>
            {
                foreach (PreparedBossEffect effect in effects)
                    effect.Apply();
            }, effects.SelectMany(effect => effect.Targets));
    }

    private BossRandomOutcome Draw(IRandom random)
    {
        int roll = random.Range(0, outcomes.Sum(outcome => Math.Max(1, outcome.weight)));
        return outcomes.First(outcome => (roll -= Math.Max(1, outcome.weight)) < 0);
    }
}
