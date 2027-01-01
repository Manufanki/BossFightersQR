using System;
using System.Collections.Generic;

// What a boss effect may use when it is prepared. All rolls happen here, once per trigger.
public interface IBossEffectContext : IBossState
{
    int Evaluate(BossEffectValue value);

    // The variable will have this value once the ability happens. The following effects see it.
    void ExpectVariable(string variable, decimal value);
    void SetVariable(string variable, decimal value);

    // The affected heroes. Rolled once per mode and shared by all effects of the same trigger.
    BossTargets GetTargets(BossTargetMode mode);

    // True if the hero prevented this ability for themselves after it was announced.
    bool IsProtected(Player player);

    // The same ability with another hero as the active one, for effects that ask each hero.
    IBossEffectContext ForHero(Player hero);

    // The following steps happen right after the effect, in the order they are requested.
    void Tell(string message, Action onDismissed = null);
    void Ask(string question, IReadOnlyList<ChoiceOption> options, Question about);
    void ChooseHero(string prompt, Action<Player> onChosen);

    // The planned attacks happen now instead of in the Attack phase.
    void ExecutePlannedAttacks(bool planNewAttacks);
}
