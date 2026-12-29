// Phase 4: the boss executes the attacks planned in Phase 1.
public sealed class AttackPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Attack;
    public AttackPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        foreach (PlannedBossAttack attack in session.Boss.PlannedAttacks)
        {
            PlannedBossAttack current = attack;
            session.Enqueue(new MessagePopupStep(current.Name, Describe(current),
                () => session.Heroes.ReceiveAttack(current)));
        }

        session.RaisePhaseTriggers(PhaseId);
    }

    // Without automatic tracking the players apply the damage to their physical counters.
    private static string Describe(PlannedBossAttack attack)
    {
        string player = $"{attack.Target.DisplayName}";
        if (attack.Damage <= 0)
            return $"{player} hat den Angriff ganz abgewehrt.";

        string status = attack.StatusEffect != StatusEffectType.None ? $" und erhält {GameText.GetTokens(1, attack.StatusEffect)}." : ".";
        return $"{player} erleidet {attack.Damage} Schaden{status}";
    }
}
