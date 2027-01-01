using System;

// Removes the status effect of the boss attack against the chosen player; damage is unchanged.
[Serializable]
public class CleanseAttackCardEffect : CardEffect
{
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        if (targetMode.TryReusePrevious(context, out Player previous))
        {
            context.Announce(Texts.Format($"Der Angriff auf {previous.DisplayName} verliert seinen Zusatzeffekt."),
                () => context.Boss.RemovePlayerAttackStatusEffect(previous));
            return;
        }

        context.ChoosePlayer(Texts.Get("Wählt einen Helden. Der Angriff auf ihn verliert seinen Zusatzeffekt, der Schaden bleibt."), new Question(QuestionKind.CleanseAttack), target =>
        {
            context.Boss.RemovePlayerAttackStatusEffect(target);
            context.Log($"Cleanse: {target.DisplayName}'s boss attack loses its status effect.");
        });
    }
}
