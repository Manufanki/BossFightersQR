using System;
using System.Collections.Generic;
using System.Linq;

// Health and status tokens of the heroes. The players choose who keeps track of them: in
// manual mode they use the physical counters and every change here is ignored; in automatic
// mode the app applies attacks, healing and poison and notices when a hero is defeated.
public sealed class HeroTracker
{
    public IReadOnlyList<Player> Players { get; }
    public bool IsAutomatic { get; private set; }

    public event Action OnModeChanged;
    public event Action<Player> OnHeroDefeated;

    public HeroTracker(IReadOnlyList<Player> players, bool isAutomatic)
    {
        Players = players;
        IsAutomatic = isAutomatic;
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

    public void Damage(Player player, int amount)
    {
        if (!IsAutomatic || player == null || amount <= 0)
            return;

        player.SetHealth(player.Health - amount);
        if (player.Health == 0)
            OnHeroDefeated?.Invoke(player);
    }

    // Negative healing is damage: some cards cost their player health.
    public void Heal(Player player, int amount)
    {
        if (amount < 0)
            Damage(player, -amount);
        else if (IsAutomatic && player != null)
            player.SetHealth(player.Health + amount);
    }

    public void AddTokens(Player player, StatusEffectType type, int amount)
    {
        if (IsAutomatic && player != null && amount > 0)
            player.SetTokens(type, player.GetTokens(type) + amount);
    }

    // Removes up to the given number of tokens, whatever their type.
    public void RemoveTokens(Player player, int amount)
    {
        if (!IsAutomatic || player == null)
            return;

        foreach (StatusEffectType type in Player.TokenTypes)
        {
            int removed = Math.Min(Math.Max(0, amount), player.GetTokens(type));
            player.SetTokens(type, player.GetTokens(type) - removed);
            amount -= removed;
        }
    }

    // A fully blocked attack also loses its status effect.
    public void ReceiveAttack(PlannedBossAttack attack)
    {
        if (attack.Damage <= 0)
            return;

        AddTokens(attack.Target, attack.StatusEffect, 1);
        Damage(attack.Target, attack.Damage);
    }

    public bool HasPoisonedHeroes => Players.Any(IsPoisoned);

    public string DescribePoison() => string.Join("\n", Players.Where(IsPoisoned).Select(player =>
        $"Player {player.PlayerNumber} takes {player.GetTokens(StatusEffectType.Poison)} damage from poison."));

    // Every poison token deals 1 damage in each Status phase; tokens stay with the hero.
    public void TickPoison()
    {
        foreach (Player player in Players)
            Damage(player, player.GetTokens(StatusEffectType.Poison));
    }

    private static bool IsPoisoned(Player player) => player.GetTokens(StatusEffectType.Poison) > 0;
}
