using System;
using UnityEngine;

public enum BossDuration
{
    // For everybody it stays until the end of the fight; for single heroes it changes one attack.
    Lasting,
    ThisRound
}

// Increases the attacks of the boss.
[Serializable]
public class BossAttackUpEffect : BossEffect
{
    public BossTargetMode targetMode = BossTargetMode.AllPlayers;
    public BossEffectValue amount;
    [Tooltip("Lasting only makes a difference for All Players.")]
    public BossDuration duration;

    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int bonus = context.Evaluate(amount);
        BossTargets targets = context.GetTargets(targetMode);
        bool isForEverybody = targetMode == BossTargetMode.AllPlayers;
        string text = Texts.Format($"Der Angriff steigt um {bonus} für {targets.Description}.");

        return new PreparedBossEffect(text, amount.IsVariable || targets.IsRolled,
            () =>
            {
                if (isForEverybody && duration == BossDuration.Lasting)
                    context.Boss.AddAttackBonus(bonus);
                else if (!targets.IsKnown)
                    context.ChooseHero(Texts.Format($"Wählt {targets.Description}. {text}"), player => context.Boss.AddAttackBonusForPlayer(player, bonus));
                else
                    foreach (Player player in targets.Players)
                        if (!context.IsProtected(player))
                            context.Boss.AddAttackBonusForPlayer(player, bonus);
            },
            // A bonus for everybody strengthens the boss, it does not target a hero.
            isForEverybody ? null : targets.Players);
    }

    public override void Check(BossNames names) => amount.Check(names);
}
