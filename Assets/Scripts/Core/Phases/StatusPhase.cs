// Phase 5: poison and fire take effect.
public sealed class StatusPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Status;
    public StatusPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        int poison = session.Boss.PoisonDamage;
        if (poison > 0)
            session.Enqueue(new MessagePopupStep("Gift", $"Der Boss erleidet {poison} Schaden durch Gift.", session.Boss.TickPoison) { IsOptional = () => true });

        HeroTracker heroes = session.Heroes;
        if (heroes.IsAutomatic && heroes.HasPoisonedHeroes)
            session.Enqueue(new MessagePopupStep("Gift", heroes.DescribePoison, heroes.TickPoison) { IsOptional = () => true });

        if (heroes.IsAutomatic)
            foreach (Player player in heroes.Players)
                for (int i = 1; i <= player.GetTokens(StatusEffectType.Fire); i++)
                    session.Enqueue(CreateFireChoice(heroes, player, i));

        session.RaisePhaseTriggers(PhaseId);
    }

    // Every fire token costs a card or health in each Status phase; tokens stay with the hero.
    private static IGameStep CreateFireChoice(HeroTracker heroes, Player player, int number)
    {
        string count = player.GetTokens(StatusEffectType.Fire) > 1 ? $" (Feuermarker {number} von {player.GetTokens(StatusEffectType.Fire)})" : string.Empty;
        return new ChoiceStep("Feuer",
            () => $"{player.DisplayName}: Decke die oberste Karte deines Nachziehstapels auf{count}.\nEntferne sie für den restlichen Bosskampf aus dem Spiel, oder lege sie ab und verliere 2 Leben.",
            new[]
            {
                new ChoiceOption("Karte entfernen"),
                new ChoiceOption("2 Leben verlieren", () => heroes.Damage(player, 2))
            });
    }
}
