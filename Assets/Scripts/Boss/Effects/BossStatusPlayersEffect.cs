using System;

// Gives status effect points to players.
[Serializable]
public class BossStatusPlayersEffect : BossHeroEffect
{
    public StatusEffectType statusEffect;
    public BossEffectValue tokens;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int count = context.Evaluate(tokens);
        return Prepare(context, who => Texts.Format($"{GameText.GetTokens(count, statusEffect)} für {who}."), tokens.IsVariable,
            player => context.Heroes.AddTokens(player, statusEffect, count));
    }

    public override void Check(BossNames names)
    {
        tokens.Check(names);
        if (statusEffect == StatusEffectType.None)
            names.Report(names.Owner, Texts.Get("Ein Statuseffekt ist nicht gewählt."));
    }
}
