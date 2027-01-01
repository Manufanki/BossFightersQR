using System;

// Reduces the boss attack against one chosen hero in the Attack phase.
[Serializable]
public class ProtectionCardEffect : CardEffect
{
    public EffectValue protection;
    public TargetMode targetMode = TargetMode.OnePlayer;

    public override void Resolve(IEffectContext context)
    {
        int amount = context.Evaluate(protection) + context.TakeBonus(CardKind.Protection);
        void Protect(Player target) =>
            HeroAbilities.AfterProtection(context, context.Boss.ReducePlayerAttackDamage(target, amount));

        if (targetMode.TryReusePrevious(context, out Player previous))
        {
            context.Announce(Texts.Format($"Schutz: Der Angriff auf {previous.DisplayName} sinkt um {amount}."),
                () => Protect(previous));
            return;
        }

        context.ChoosePlayer(Texts.Format($"Schutz: Wählt einen Helden. Der Angriff auf ihn sinkt um {amount}."), new Question(QuestionKind.Protect, amount), target =>
        {
            Protect(target);
            context.Log($"Protection: {target.DisplayName}'s boss attack is reduced by {amount}.");
        });
    }
}
