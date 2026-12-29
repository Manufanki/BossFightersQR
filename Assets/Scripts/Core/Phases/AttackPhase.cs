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
            session.Enqueue(new MessagePopupStep($"Boss Attack: {current.Name}", Describe(current),
                () => session.Heroes.ReceiveAttack(current)));
        }

        session.RaisePhaseTriggers(PhaseId);
    }

    // Without automatic tracking the players apply the damage to their physical counters.
    private static string Describe(PlannedBossAttack attack)
    {
        string player = $"Player {attack.Target.PlayerNumber}";
        if (attack.Damage <= 0)
            return $"{player} takes 0 damage (attack was protected).";

        string status = attack.StatusEffect != StatusEffectType.None ? $" and gains {attack.StatusEffect} status." : ".";
        return $"{player} takes {attack.Damage} damage{status}";
    }
}
