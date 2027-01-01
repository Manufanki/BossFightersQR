using System;
using System.Linq;

// What the damage is multiplied with, separately for every hero.
public enum BossDamagePer { Once, HandCard, PoisonToken, PanicToken, ParalysisToken, FireToken, Curse }

// Deals instant damage to hero health.
[Serializable]
public class BossDamagePlayersEffect : BossHeroEffect
{
    private const int MostHandCards = 10;

    public BossEffectValue damage;
    public BossDamagePer per;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int amount = context.Evaluate(damage);
        return Prepare(context, who => $"{amount} Schaden{DescribePer()} für {who}.", damage.IsVariable, player => Hurt(context, player, amount));
    }

    private void Hurt(IBossEffectContext context, Player player, int amount)
    {
        // Hands are physical, so the players have to count them.
        if (per == BossDamagePer.HandCard && context.Heroes.IsAutomatic)
            context.Ask($"{player.DisplayName}: Wie viele Handkarten hast du?",
                Enumerable.Range(0, MostHandCards + 1).Select(count =>
                    new ChoiceOption(count.ToString(), () => context.Heroes.Damage(player, amount * count))).ToArray(),
                new Question(QuestionKind.HandCards, hero: player));
        else
            context.Heroes.Damage(player, amount * Count(player));
    }

    private int Count(Player player)
    {
        switch (per)
        {
            case BossDamagePer.PoisonToken: return player.GetTokens(StatusEffectType.Poison);
            case BossDamagePer.PanicToken: return player.GetTokens(StatusEffectType.Panic);
            case BossDamagePer.ParalysisToken: return player.GetTokens(StatusEffectType.Paralysis);
            case BossDamagePer.FireToken: return player.GetTokens(StatusEffectType.Fire);
            case BossDamagePer.Curse: return player.HiddenCurses + player.Curses.Count;
            default: return 1;
        }
    }

    private string DescribePer()
    {
        switch (per)
        {
            case BossDamagePer.HandCard: return " pro Handkarte";
            case BossDamagePer.PoisonToken: return " pro Giftmarker";
            case BossDamagePer.PanicToken: return " pro Panikmarker";
            case BossDamagePer.ParalysisToken: return " pro Lähmungsmarker";
            case BossDamagePer.FireToken: return " pro Feuermarker";
            case BossDamagePer.Curse: return " pro Fluch";
            default: return string.Empty;
        }
    }

    public override void Check(BossNames names) => damage.Check(names);
}
