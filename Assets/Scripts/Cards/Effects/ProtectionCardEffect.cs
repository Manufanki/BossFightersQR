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
            context.Report($"Schutz: Der Angriff auf {previous.DisplayName} sinkt um {amount}.",
                () => context.Boss.ReducePlayerAttackDamage(previous, amount));
            return;
        }

        context.ChoosePlayer($"Schutz: Wählt einen Helden. Der Angriff auf ihn sinkt um {amount}.", target =>
        {
            context.Boss.ReducePlayerAttackDamage(target, amount);
            context.Log($"Protection: {target.DisplayName}'s boss attack is reduced by {amount}.");
        });
    }
}
