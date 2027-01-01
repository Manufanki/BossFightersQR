using System;

// Restores health, or costs health if the value is negative.
[Serializable]
public class HealCardEffect : CardEffect
{
    public EffectValue healing;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(healing);
        if (context.Heroes.IsAutomatic)
        {
            targetMode.Affect(context, amount < 0 ? Texts.Format($"{-amount} Leben verlieren") : Texts.Format($"{amount} Leben zurück"),
                amount < 0 ? Question.None : new Question(QuestionKind.Heal, amount), player => context.Heroes.Heal(player, amount));
            return;
        }

        context.Report(amount < 0
            ? Texts.Format($"{targetMode.Describe(context)}: {-amount} Leben verlieren. Passt den Lebenszähler an.")
            : Texts.Format($"{targetMode.Describe(context)}: {amount} Leben zurück. Passt den Lebenszähler an."));
    }
}
