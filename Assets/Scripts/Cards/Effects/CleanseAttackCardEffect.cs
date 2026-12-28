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
            context.Report($"Player {previous.PlayerNumber}'s boss attack loses its status effect.",
                () => context.Boss.RemovePlayerAttackStatusEffect(previous));
            return;
        }

        context.ChoosePlayer("Choose a player whose boss attack loses its status effect (damage is unchanged).", target =>
        {
            context.Boss.RemovePlayerAttackStatusEffect(target);
            context.Log($"Cleanse: Player {target.PlayerNumber}'s boss attack loses its status effect.");
        });
    }
}
