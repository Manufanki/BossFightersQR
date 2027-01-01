using System;
using System.Linq;

// The player takes over the boss attack against another hero. Their own attack is dropped.
[Serializable]
public class RedirectAttackCardEffect : CardEffect
{
    public override void Resolve(IEffectContext context)
    {
        bool IsThreatened(Player other) => other != context.Player && context.Boss.GetPlannedAttack(other)?.Damage > 0;
        if (!context.Heroes.Players.Any(IsThreatened))
        {
            context.Report(Texts.Get("Kein anderer Held ist bedroht. Es passiert nichts."));
            return;
        }

        context.ChoosePlayer(Texts.Get("Wählt den Helden, dessen Angriff du übernimmst. Der Angriff auf dich entfällt."), new Question(QuestionKind.RedirectAttack),
            target => context.Boss.RedirectAttack(target, context.Player), IsThreatened);
    }
}
