using System;
using UnityEngine;

// Puts something of the boss in front of a hero, e.g. a bomb or a doll. It stays there until
// another hero gets it. Other effects reach that hero as Marked Player.
[Serializable]
public class BossMarkHeroEffect : BossHeroEffect
{
    [Tooltip("What the players see next to the name of the hero.")]
    public string mark;

    public BossMarkHeroEffect() => targetMode = BossTargetMode.RandomPlayer;

    public override PreparedBossEffect Prepare(IBossEffectContext context) =>
        Prepare(context, who => Texts.Format($"{mark} liegt jetzt vor: {who}."), false, player => context.Boss.MarkHero(player, mark));

    public override void Check(BossNames names)
    {
        if (string.IsNullOrEmpty(mark))
            names.Report(names.Owner, Texts.Get("Die Marke hat keinen Namen."));
    }
}
