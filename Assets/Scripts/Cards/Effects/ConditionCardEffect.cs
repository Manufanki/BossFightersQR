using System;

public enum CardCondition { PlayerHealth, AttackDamage }

// The effects below on the card only happen if the condition is true.
[Serializable]
public class ConditionCardEffect : CardEffect
{
    public CardCondition condition;
    public int minimum;

    public override void Resolve(IEffectContext context)
    {
        if (condition == CardCondition.AttackDamage)
        {
            Continue(context, context.AttackDamage >= minimum);
            return;
        }

        if (context.Heroes.IsAutomatic)
        {
            Continue(context, context.Player.Health >= minimum);
            return;
        }

        context.Choose(Texts.Format($"{context.Player.DisplayName}: Hast du {minimum} Lebenspunkte oder mehr?"), Question.None,
            new ChoiceOption(Texts.Get("Ja")), new ChoiceOption(Texts.Get("Nein"), context.SkipRemainingEffects));
    }

    private static void Continue(IEffectContext context, bool isTrue)
    {
        if (!isTrue)
            context.SkipRemainingEffects();
    }
}
