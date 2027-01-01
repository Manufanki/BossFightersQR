using System;
using System.Collections.Generic;
using System.Linq;

// Health, status tokens and curses of the heroes. The players choose who keeps track of them: in
// manual mode they use the physical counters and every change here is ignored; in automatic
// mode the app applies attacks, healing, tokens and curses and notices when a hero is defeated.
public sealed class HeroTracker
{
    private readonly CurseDeck _curseDeck;

    public IReadOnlyList<Player> Players { get; }
    public bool IsAutomatic { get; private set; }

    // Null if the players move real cards.
    public ICardTable CardTable { get; set; }

    public event Action OnModeChanged;
    public event Action<Player> OnHeroDefeated;
    public event Action<Player, int> OnHealthLost;

    // Asked before a hero loses health while someone holds a card that can prevent it. The
    // answer comes later: the action lets the loss happen.
    public Action<Player, int, Action> OnPreventableDamage { get; set; }

    public HeroTracker(IReadOnlyList<Player> players, bool isAutomatic, CurseDeck curseDeck = null)
    {
        Players = players;
        IsAutomatic = isAutomatic;
        _curseDeck = curseDeck;
        foreach (Player player in players)
            player.ResetVitals();
    }

    // May change during a fight; the last known values are kept and can be corrected by hand.
    public void SetAutomatic(bool isAutomatic)
    {
        if (IsAutomatic == isAutomatic)
            return;

        IsAutomatic = isAutomatic;
        OnModeChanged?.Invoke();
    }

    // onLost runs if the hero really lost the health.
    public void Damage(Player player, int amount, Action onLost = null)
    {
        if (!IsAutomatic || player == null || amount <= 0)
            return;

        void Lose()
        {
            player.SetHealth(player.Health - amount);
            if (player.Health == 0)
            {
                OnHeroDefeated?.Invoke(player);
                return;
            }
            OnHealthLost?.Invoke(player, amount);
            onLost?.Invoke();
        }

        if (OnPreventableDamage != null && Players.Any(holder => holder.HasWard(Ward.HealthLoss)))
            OnPreventableDamage(player, amount, Lose);
        else
            Lose();
    }

    // Negative healing is damage: some cards cost their player health.
    public void Heal(Player player, int amount)
    {
        if (amount < 0)
            Damage(player, -amount);
        else if (IsAutomatic && player != null)
            player.SetHealth(player.Health + amount);
    }

    // Slime cards go to the hand of the player, so the app has nothing to track.
    public void AddTokens(Player player, StatusEffectType type, int amount)
    {
        if (!IsAutomatic || player == null || amount <= 0)
            return;

        if (type == StatusEffectType.Curse)
            player.AddHiddenCurses(amount);
        else if (type == StatusEffectType.Slime)
            CardTable?.GiveSlime(player, amount);
        else
            player.SetTokens(type, player.GetTokens(type) + amount);
    }

    public void RemoveToken(Player player, StatusEffectType type)
    {
        if (IsAutomatic && player != null)
            player.SetTokens(type, player.GetTokens(type) - 1);
    }

    // A fully blocked attack also loses its status effect. onHurt runs if the hero loses health;
    // without automatic tracking the app has to assume that.
    public void ReceiveAttack(PlannedBossAttack attack, Action onHurt = null)
    {
        if (attack.Damage <= 0)
            return;
        if (!IsAutomatic)
        {
            onHurt?.Invoke();
            return;
        }

        Player target = attack.Target;
        AddTokens(target, attack.StatusEffect, attack.StatusTokens);
        Damage(target, attack.Damage, () =>
        {
            foreach (CurseCardData curse in target.Curses.Where(curse => curse.rule == CurseRule.WhenHurtByBossAttack).ToArray())
                Suffer(target, curse);
            onHurt?.Invoke();
        });
    }

    public bool HasPoisonedHeroes => Players.Any(IsPoisoned);

    public string DescribePoison() => string.Join("\n", Players.Where(IsPoisoned).Select(player =>
        Texts.Format($"{player.DisplayName} erleidet {player.GetTokens(StatusEffectType.Poison)} Schaden durch Gift.")));

    // Every poison token deals 1 damage in each Status phase; tokens stay with the hero.
    public void TickPoison()
    {
        foreach (Player player in Players)
            Damage(player, player.GetTokens(StatusEffectType.Poison));
    }

    private static bool IsPoisoned(Player player) => player.GetTokens(StatusEffectType.Poison) > 0;

    // Turns the face-down curses into cards. They only count once they are revealed.
    public IReadOnlyList<(Player Player, CurseCardData Curse)> DrawCurses()
    {
        var drawn = new List<(Player, CurseCardData)>();
        foreach (Player player in Players)
        {
            for (int i = 0; i < player.HiddenCurses; i++)
            {
                CurseCardData curse = _curseDeck?.Draw();
                if (curse != null)
                    drawn.Add((player, curse));
            }
            player.ClearHiddenCurses();
        }
        return drawn;
    }

    public void RevealCurse(Player player, CurseCardData curse)
    {
        if (curse.rule == CurseRule.WhenRevealed)
            Suffer(player, curse);

        if (curse.duration == CurseDuration.Immediate)
            _curseDeck.Discard(curse);
        else
            player.AddCurse(curse);
    }

    // What a curse with tokens or damage does to its hero.
    public void Suffer(Player player, CurseCardData curse)
    {
        if (curse.token == StatusEffectType.None)
            Damage(player, curse.amount);
        else
            AddTokens(player, curse.token, curse.amount);
    }

    public void DiscardCurse(Player player, CurseCardData curse)
    {
        player.RemoveCurse(curse);
        _curseDeck?.Discard(curse);
    }

    // At the end of the Action phase only the permanent curses stay.
    public void DiscardTemporaryCurses()
    {
        foreach (Player player in Players)
            foreach (CurseCardData curse in player.Curses.Where(curse => curse.duration == CurseDuration.UntilEndOfActionPhase).ToArray())
                DiscardCurse(player, curse);
    }
}
