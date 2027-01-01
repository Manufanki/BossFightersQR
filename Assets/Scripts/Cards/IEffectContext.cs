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

    // The strength of all attacks this card has dealt so far.
    int AttackDamage { get; }

    // What earlier cards add to the first effect of this kind on this card. Can be taken once.
    int TakeBonus(CardKind kind, DamageType type = DamageType.None);

    bool WasAttackPlayedThisRound(DamageType type);
    void RegisterAttack(DamageType type, int amount);

    // Shows a popup; onAcknowledged runs when the players close it.
    void Report(string message, Action onAcknowledged = null);

    // Like Report, but for something the screen shows anyway. Players can switch these popups off.
    void Announce(string message, Action onAcknowledged = null);

    // Asks a question the players answer by tapping one of the options.
    void Choose(string question, Question about, params ChoiceOption[] options);

    // Shows the prompt, then waits for a player panel click and remembers the target.
    // canChoose limits the choice, e.g. to a second, different player.
    void ChoosePlayer(string prompt, Question about, Action<Player> onChosen, Func<Player, bool> canChoose = null);

    // Shows the prompt, then waits for a shield icon click.
    void ChooseShield(string prompt, Action<ShieldType> onChosen);

    // The acting player keeps the turn for additional actions.
    void GrantExtraActions(int count);

    // Announces and grants additional actions, unless the card is played without its lightning.
    void GrantLightning(int count);

    // The target plays a card right now; this card continues afterwards.
    void GrantExtraTurn(Player target, CardPlay play = default);

    // The effects below on this card do not happen.
    void SkipRemainingEffects();

    // Changes the next card anyone plays.
    void ModifyNextCard(NextCardCardEffect modifier);

    // Plays the last card with an attack again. False if there was none.
    bool RepeatLastAttackCard();

    // True for the first wound the boss takes in the running turn.
    bool TryClaimFirstWound();

    void PreventNextRecurringAbility();

    void Log(string message);
}
