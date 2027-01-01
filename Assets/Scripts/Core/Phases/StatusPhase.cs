// Phase 5: poison and fire take effect.
public sealed class StatusPhase : PopupPhase
{
    public override GamePhase PhaseId => GamePhase.Status;
    public StatusPhase(string instructionText) : base(instructionText) { }

    public override void Execute(GameSession session)
    {
        int poison = session.Boss.PoisonDamage;
        if (poison > 0)
            session.Enqueue(new MessagePopupStep(Texts.Get("Gift"), Texts.Format($"Der Boss erleidet {poison} Schaden durch Gift."), session.Boss.TickPoison) { IsOptional = () => true });

        HeroTracker heroes = session.Heroes;
        if (heroes.IsAutomatic && heroes.HasPoisonedHeroes)
            session.Enqueue(new MessagePopupStep(Texts.Get("Gift"), heroes.DescribePoison, heroes.TickPoison) { IsOptional = () => true });

        if (heroes.IsAutomatic)
            foreach (Player player in heroes.Players)
                for (int i = 1; i <= player.GetTokens(StatusEffectType.Fire); i++)
                    session.Enqueue(CreateFireChoice(session, player, i));

        session.RaisePhaseTriggers(PhaseId);
    }

    // Every fire token costs a card or health in each Status phase; tokens stay with the hero.
    private static IGameStep CreateFireChoice(GameSession session, Player player, int number)
    {
        string count = player.GetTokens(StatusEffectType.Fire) > 1 ? Texts.Format($" (Feuermarker {number} von {player.GetTokens(StatusEffectType.Fire)})") : string.Empty;
        return new ChoiceStep(Texts.Get("Feuer"),
            () => Texts.Format($"{Reveal(session, player)}{count}.\nEntferne sie für den restlichen Bosskampf aus dem Spiel, oder lege sie ab und verliere 2 Leben."),
            new[]
            {
                new ChoiceOption(Texts.Get("Karte entfernen"), () => session.Table?.BurnTop(player, true)),
                new ChoiceOption(Texts.Get("2 Leben verlieren"), () =>
                {
                    session.Table?.BurnTop(player, false);
                    session.Heroes.Damage(player, 2);
                })
            }) { Hero = player, Question = new Question(QuestionKind.Fire, hero: player) };
    }

    private static string Reveal(GameSession session, Player player) => !session.UsesVirtualCards(player)
        ? Texts.Format($"{player.DisplayName}: Decke die oberste Karte deines Nachziehstapels auf")
        : Texts.Format($"{player.DisplayName}: Die oberste Karte deines Nachziehstapels ist „{session.Table.RevealTop(player)?.Title ?? Texts.Get("keine")}“");
}
