using System;

// The game only tells the players what to do with their cards. Here it really happens.
[Serializable]
public class TableDrawCardEffect : DrawCardEffect
{
    public override void Resolve(IEffectContext context)
    {
        int count = context.Evaluate(cardsToDraw);
        context.Report("Karten", () => Table.Current.DrawByCard(context, targetMode, count));
    }
}

[Serializable]
public class TableSpecialCardEffect : SpecialCardEffect
{
    public override void Resolve(IEffectContext context)
    {
        Table.Current.PrepareSpecial(description);
        base.Resolve(context);
    }
}

[Serializable]
public class TableBossCardsEffect : BossCardsEffect
{
    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int count = context.Evaluate(cards);
        return Prepare(context, who => $"Karten für {who}.", true, player => Table.Current.MoveByBoss(player, action, count));
    }
}

[Serializable]
public class TableBossStatusPlayersEffect : BossStatusPlayersEffect
{
    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        if (statusEffect != StatusEffectType.Slime)
            return base.Prepare(context);

        int count = context.Evaluate(tokens);
        return Prepare(context, who => $"Schleim für {who}.", true, player => Table.Current.GiveSlime(player, count));
    }
}
