using System;

// Everything a card effect may use while it resolves. The context tracks the interactions an
// effect starts and continues with the card's next effect once all of them are finished, so
// effects never have to signal their own completion.
public interface IEffectContext
{
    Player Player { get; }
    BossController Boss { get; }
    HeroTracker Heroes { get; }

    // The player chosen by an earlier effect of the same card, or null.
    Player PreviousTarget { get; }

    // Evaluates a value once; random ranges are rolled on every call.
    int Evaluate(EffectValue value);

    bool WasAttackPlayedThisRound(DamageType type);
    void RegisterAttack(DamageType type, int amount);

    // Shows a popup; onAcknowledged runs when the players close it.
    void Report(string message, Action onAcknowledged = null);

    // Shows the prompt, then waits for a player panel click and remembers the target.
    // canChoose limits the choice, e.g. to a second, different player.
    void ChoosePlayer(string prompt, Action<Player> onChosen, Func<Player, bool> canChoose = null);

    // Shows the prompt, then waits for a shield icon click.
    void ChooseShield(string prompt, Action<ShieldType> onChosen);

    // The acting player keeps the turn for additional actions.
    void GrantExtraActions(int count);

    // The target plays a card right now; this card continues afterwards.
    void GrantExtraTurn(Player target);

    void Log(string message);
}
