using System;
using System.Linq;

// Removes status tokens, e.g. poison, from heroes.
[Serializable]
public class RemoveStatusCardEffect : CardEffect
{
    public EffectValue tokensToRemove;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(tokensToRemove);
        if (context.Heroes.IsAutomatic)
        {
            targetMode.Affect(context, Texts.Count(amount, "bis zu {0} Marker entfernen", "bis zu {0} Marker entfernen"), new Question(QuestionKind.RemoveTokens, amount),
                player => RemoveTokens(context, player, amount));
            return;
        }

        context.Report(Texts.Count(amount, "{1}: bis zu {0} Marker entfernen.", "{1}: bis zu {0} Marker entfernen.", targetMode.Describe(context)));
    }

    // Asks which token goes whenever the hero has different ones and cannot get rid of all.
    private static void RemoveTokens(IEffectContext context, Player player, int amount)
    {
        while (amount > 0)
        {
            StatusEffectType[] types = Player.TokenTypes.Where(type => player.GetTokens(type) > 0).ToArray();
            if (types.Length == 0)
                return;

            if (types.Length > 1 && types.Sum(player.GetTokens) > amount)
            {
                int left = amount - 1;
                context.Choose(Texts.Format($"{player.DisplayName}: Welchen Marker entfernst du?"), new Question(QuestionKind.TokenToRemove, hero: player) { Tokens = types }, types.Select(type =>
                    new ChoiceOption(GameText.GetName(type), () =>
                    {
                        context.Heroes.RemoveToken(player, type);
                        RemoveTokens(context, player, left);
                    })).ToArray());
                return;
            }

            context.Heroes.RemoveToken(player, types[0]);
            amount--;
        }
    }
}
