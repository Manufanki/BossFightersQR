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
            context.Report("Lege 1 aktiven Fluch aus der Auslage eines Helden auf den Fluch-Ablagestapel.");
            return;
        }

        if (context.Heroes.Players.All(player => player.Curses.Count == 0))
        {
            context.Report("Kein Held hat einen aktiven Fluch.");
            return;
        }

        context.ChoosePlayer("Wählt einen Helden, der einen Fluch verliert.", target => RemoveCurse(context, target),
            player => player.Curses.Count > 0);
    }

    private static void RemoveCurse(IEffectContext context, Player target)
    {
        if (target.Curses.Count == 1)
        {
            context.Heroes.DiscardCurse(target, target.Curses[0]);
            return;
        }

        context.Choose($"{target.DisplayName}: Welchen Fluch wirst du los?", target.Curses.Select(curse =>
            new ChoiceOption(curse.EffectText, () => context.Heroes.DiscardCurse(target, curse))).ToArray());
    }
}
