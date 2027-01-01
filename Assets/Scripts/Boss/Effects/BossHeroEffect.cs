using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Which of the targeted heroes are really hit.
public enum BossHeroFilter { Everyone, WithStatus, WithoutStatus }

// Base class for effects that hit heroes.
[Serializable]
public abstract class BossHeroEffect : BossEffect
{
    public BossTargetMode targetMode = BossTargetMode.AllPlayers;
    public BossHeroFilter filter;
    [Tooltip("Only used with a filter.")]
    public StatusEffectType filterStatus = StatusEffectType.Poison;

    // Runs apply for every affected hero who is not protected when the ability takes effect.
    protected PreparedBossEffect Prepare(IBossEffectContext context, Func<string, string> describe, bool isRolled, Action<Player> apply)
    {
        BossTargets targets = context.GetTargets(targetMode);
        string who = targets.Description;
        if (filter != BossHeroFilter.Everyone)
            who += $" {(filter == BossHeroFilter.WithStatus ? Texts.Get("mit") : Texts.Get("ohne"))} {GameText.GetName(filterStatus)}";

        return new PreparedBossEffect(describe(who), isRolled || targets.IsRolled || context.Heroes.IsAutomatic,
            () =>
            {
                foreach (Player player in targets.Players.Where(player => !context.IsProtected(player) && Fits(context, player)))
                    apply(player);
            }, targets.Players);
    }

    private bool Fits(IBossState state, Player player)
    {
        // Only the players know the tokens.
        if (filter == BossHeroFilter.Everyone || !state.Heroes.IsAutomatic)
            return true;

        bool has = filterStatus == StatusEffectType.Curse
            ? player.HiddenCurses + player.Curses.Count > 0
            : player.GetTokens(filterStatus) > 0;
        return has == (filter == BossHeroFilter.WithStatus);
    }
}
