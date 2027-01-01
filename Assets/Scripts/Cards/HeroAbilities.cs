// The abilities on the upgraded hero and class cards that change how cards work. The halfling
// (GameSession) and the mage (GameSession) react to the fight instead of to an effect.
public static class HeroAbilities
{
    public const int HalflingShieldDamage = 4;
    private const int ElfSupportBonus = 2;

    // Warrior: the first attack of the round does not cause the effect of the shield it hits.
    public static bool IgnoresShieldEffect(Player player) =>
        player.Has(ClassType.Warrior) && !player.HasAttackedThisRound;

    // Rogue: supports need no attack before them.
    public static bool CanSupportWithoutAttack(Player player) => player.Has(ClassType.Rogue);

    // Elf: supports are stronger after an own attack of the same type.
    public static int GetSupportBonus(Player player, DamageType type) =>
        player.Has(HeroType.Elf) && player.HasAttackedThisRoundWith(type) ? ElfSupportBonus : 0;

    // Troll: the first time in a turn an attack costs the boss health, another card follows.
    public static void AfterAttack(IEffectContext context, DamageType type, int healthLost)
    {
        Player player = context.Player;
        if (!type.IsAttack() || healthLost <= 0 || !player.Has(HeroType.Troll) || !context.TryClaimFirstWound())
            return;

        context.Report(Texts.Format($"{player.DisplayName}: Spiele die oberste Karte deines Nachziehstapels oder nutze Opas Glasauge."),
            () => context.GrantExtraTurn(player, CardPlay.FromPile(canSortPile: true)));
    }

    // Druid: the first protection of the round has an additional lightning.
    // Dwarf: blocking a boss attack completely allows another attack.
    public static void AfterProtection(IEffectContext context, bool wasFullyBlocked)
    {
        Player player = context.Player;
        bool isFirst = !player.HasProtectedThisRound;
        player.RecordProtection();

        if (isFirst && player.Has(ClassType.Druid))
            context.GrantLightning(1);

        if (wasFullyBlocked && player.Has(HeroType.Dwarf))
            context.Choose(Texts.Format($"{player.DisplayName}: Die Attacke ist ganz abgewehrt. Möchtest du eine Handkarte mit einem Angriff spielen oder den Trinkschlauch nutzen?"),
                new Question(QuestionKind.DwarfAttack, hero: player),
                new ChoiceOption(Texts.Get("Ja"), () => context.GrantExtraTurn(player, CardPlay.WithAttack())),
                new ChoiceOption(Texts.Get("Nein")));
    }
}
