using System;

// Attacks and supports of the heroes are weaker for the rest of the round.
[Serializable]
public class BossWeakenHeroesEffect : BossHeroEffect
{
    public BossEffectValue amount;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int penalty = context.Evaluate(amount);
        return Prepare(context, who => Texts.Format($"Angriffe und Verstärkungen sinken bis zum Ende der Runde um {penalty} für {who}."),
            amount.IsVariable, player => player.AddAttackPenalty(penalty));
    }

    public override void Check(BossNames names) => amount.Check(names);
}
