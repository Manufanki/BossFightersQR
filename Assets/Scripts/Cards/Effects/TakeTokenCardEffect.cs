using System;
using System.Linq;

// The player has to take a status token of their choice.
[Serializable]
public class TakeTokenCardEffect : CardEffect
{
    public override void Resolve(IEffectContext context)
    {
        if (!context.Heroes.IsAutomatic)
        {
            context.Report(Texts.Format($"{context.Player.DisplayName}: Nimm dir 1 Statusmarke deiner Wahl aus dem Vorrat."));
            return;
        }

        context.Choose(Texts.Format($"{context.Player.DisplayName}: Welche Statusmarke nimmst du dir?"), new Question(QuestionKind.TokenToTake, hero: context.Player) { Tokens = Player.TokenTypes }, Player.TokenTypes.Select(type =>
            new ChoiceOption(GameText.GetName(type), () => context.Heroes.AddTokens(context.Player, type, 1))).ToArray());
    }
}
