using System;

// Reduces the boss attack against one chosen hero in the Attack phase.
[Serializable]
public class ProtectionCardEffect : CardEffect
{
    public EffectValue protection;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(protection);

        if (targetMode.TryReusePrevious(context, out Player previous))
        {
            context.Report($"Protection: Player {previous.PlayerNumber}'s boss attack is reduced by {amount}.",
                () => context.Boss.ReducePlayerAttackDamage(previous, amount));
            return;
        }

        context.ChoosePlayer($"Protection: after closing this, choose a player to reduce their boss attack by {amount}.", target =>
        {
            context.Boss.ReducePlayerAttackDamage(target, amount);
            context.Log($"Protection: Player {target.PlayerNumber}'s boss attack is reduced by {amount}.");
        });
    }
}
