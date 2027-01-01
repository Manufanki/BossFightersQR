using System;
using System.Linq;

// Discards an active curse of one hero.
[Serializable]
public class RemoveCurseCardEffect : CardEffect
{
    public override void Resolve(IEffectContext context)
    {
        if (!context.Heroes.IsAutomatic)
        {
            context.Report(Texts.Get("Lege 1 aktiven Fluch aus der Auslage eines Helden auf den Fluch-Ablagestapel."));
            return;
        }

        if (context.Heroes.Players.All(player => player.Curses.Count == 0))
        {
            context.Report(Texts.Get("Kein Held hat einen aktiven Fluch."));
            return;
        }

        context.ChoosePlayer(Texts.Get("Wählt einen Helden, der einen Fluch verliert."), new Question(QuestionKind.RemoveCurse), target => RemoveCurse(context, target),
            player => player.Curses.Count > 0);
    }

    private static void RemoveCurse(IEffectContext context, Player target)
    {
        if (target.Curses.Count == 1)
        {
            context.Heroes.DiscardCurse(target, target.Curses[0]);
            return;
        }

        context.Choose(Texts.Format($"{target.DisplayName}: Welchen Fluch wirst du los?"), new Question(QuestionKind.CurseToRemove, hero: target), target.Curses.Select(curse =>
            new ChoiceOption(curse.EffectText, () => context.Heroes.DiscardCurse(target, curse))).ToArray());
    }
}
