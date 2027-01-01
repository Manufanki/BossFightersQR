using System;

// The acting player chooses a player (including themselves) to take an immediate turn.
// With TargetMode.ActivePlayer it behaves like Lightning: the acting player gets the action.
[Serializable]
public class ExtraTurnCardEffect : CardEffect
{
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        if (targetMode == TargetMode.ActivePlayer)
        {
            context.Announce(Texts.Format($"{context.Player.DisplayName} führt sofort 1 weitere Aktion durch."),
                () => context.GrantExtraActions(1));
            return;
        }

        if (targetMode.TryReusePrevious(context, out Player previous))
        {
            context.Announce(Texts.Format($"{previous.DisplayName} ist sofort an der Reihe."), () => context.GrantExtraTurn(previous));
            return;
        }

        context.ChoosePlayer(Texts.Get("Wählt einen Helden, der sofort an der Reihe ist. Du darfst auch dich selbst wählen."), new Question(QuestionKind.ExtraTurn), target => context.GrantExtraTurn(target));
    }
}
