using System.Linq;

// The text of a card, written from its effects.
public static class CardWords
{
    [TextSource] private const string Leaves = "Entferne diese Karte für den restlichen Bosskampf aus dem Spiel.";

    // For you, one hero and several heroes.
    [TextSource] private static readonly string[] Lose = { "verlierst", "verliert", "verlieren" };
    [TextSource] private static readonly string[] Regain = { "erhältst", "erhält", "erhalten" };
    [TextSource] private static readonly string[] Put = { "legst", "legt", "legen" };
    [TextSource] private static readonly string[] Draw = { "ziehst", "zieht", "ziehen" };
    [TextSource] private static readonly string[] May = { "darfst", "darf", "dürfen" };
    [TextSource] private static readonly string[] Play = { "spielst", "spielt", "spielen" };

    public static string Describe(CardData card)
    {
        string text = string.Join("\n", card.effects.Where(effect => effect != null).Select(Describe));
        // Some instructions say so themselves.
        return card.leavesFight && !text.Contains("restlichen Bosskampf") && !text.Contains(Texts.Get(Leaves)) ? $"{text}\n{Texts.Get(Leaves)}" : text;
    }

    public static string Describe(CardEffect effect)
    {
        string text = GetText(effect);
        // Some sentences start with a word that is small elsewhere.
        if (!(effect is SpecialCardEffect) && text.Length > 0)
            text = char.ToUpper(text[0]) + text.Substring(1);
        return text.EndsWith(".") || text.EndsWith("!") ? text : text + ".";
    }

    private static string GetText(CardEffect effect)
    {
        switch (effect)
        {
            case AttackCardEffect attack:
                string damage = BossWords.Describe(attack.damage);
                string hit = attack.damageType == DamageType.Poison ? Texts.Format($"Der Boss erhält {damage} Gift")
                    : attack.damageType == DamageType.True ? Texts.Format($"Der Boss verliert sofort {damage} Leben") : BossWords.Describe(attack, null);
                return attack.ignoresShieldEffect ? Texts.Format($"{hit}. Dies löst den Effekt des Boss-Schilds nicht aus") : hit;
            case ProtectionCardEffect protection when protection.targetMode == TargetMode.OnePlayer:
                return Texts.Format($"Schutz {BossWords.Describe(protection.protection)}");
            case HealCardEffect heal:
                return heal.healing.IsNegative ? Texts.Format($"{GetHero(heal.targetMode, Lose)} {-heal.healing.constant} Leben")
                    : Texts.Format($"{GetHero(heal.targetMode, Regain)} {BossWords.Describe(heal.healing)} Leben");
            case RemoveStatusCardEffect remove:
                return $"{GetHero(remove.targetMode, Lose)} {Count(remove.tokensToRemove, Texts.In("Satz", "Statusmarke"), Texts.In("Satz", "Statusmarken"))}";
            case DrawCardEffect draw when draw.cardsToDraw.IsNegative:
                string back = Count(new EffectValue { constant = -draw.cardsToDraw.constant }, Texts.In("Satz", "Handkarte"), Texts.In("Satz", "Handkarten"));
                return Texts.Format($"{GetHero(draw.targetMode, Put)} {back} auf den Nachziehstapel");
            case DrawCardEffect draw:
                return $"{GetHero(draw.targetMode, Draw)} {Count(draw.cardsToDraw, Texts.In("Satz", "Karte"), Texts.In("Satz", "Karten"))}";
            case ExtraTurnCardEffect turn:
                return Texts.Format($"{GetHero(turn.targetMode, May)} sofort 1 Aktion ausführen");
            case LightningCardEffect lightning:
                return lightning.additionalActions == 1 ? Texts.Get("Führe 1 weitere Aktion aus") : Texts.Format($"Führe {lightning.additionalActions} weitere Aktionen aus");
            case PlayFromPileCardEffect pile:
                string cards = pile.cards == 1 ? Texts.In("Satz", "die oberste Karte") : Texts.Format($"die obersten {pile.cards} Karten");
                string play = Texts.Format($"{GetHero(pile.targetMode, Play)} sofort {cards} vom Nachziehstapel");
                return pile.ignoresLightning ? Texts.Format($"{play}. Blitze darauf zählen nicht") : play;
            case NextCardCardEffect next:
                return $"{BossWords.Describe(next, null)} {DescribeChange(next)}";
            case ShieldStrikeCardEffect strike:
                string text = Texts.Format($"Senke einen Boss-Schild deiner Wahl um {BossWords.Describe(strike.damage)}");
                if (strike.suppressShieldTrigger)
                    text = Texts.Format($"{text}. Dies löst seinen Effekt nicht aus");
                return strike.poisonOnBreak.mode != EffectValue.Mode.Constant || strike.poisonOnBreak.constant > 0
                    ? Texts.Format($"{text}. Zerbricht er, erhält der Boss {BossWords.Describe(strike.poisonOnBreak)} Gift") : text;
            case PoisonBurstCardEffect burst:
                string works = burst.times == 1 ? Texts.Get("Das Gift des Bosses wirkt sofort") : Texts.Format($"Das Gift des Bosses wirkt sofort {burst.times}-mal");
                return burst.removesTokens ? Texts.Format($"{works}. Danach verliert er alle Giftmarker") : works;
            default:
                return BossWords.Describe(effect, null);
        }
    }

    private static string GetHero(TargetMode mode, string[] verb)
    {
        string you = Texts.Get(verb[0]), one = Texts.Get(verb[1]), many = Texts.Get(verb[2]);
        switch (mode)
        {
            case TargetMode.ActivePlayer: return Texts.Format($"Du {you}");
            case TargetMode.OnePlayer: return Texts.Format($"Ein Held deiner Wahl {one}");
            case TargetMode.TwoPlayers: return Texts.Format($"Zwei Helden deiner Wahl {many} je");
            case TargetMode.AllPlayers: return Texts.Format($"Alle Helden {many} je");
            default: return Texts.Format($"Derselbe Held {one}");
        }
    }

    private static string Count(EffectValue value, string one, string many) =>
        $"{BossWords.Describe(value)} {(value.mode == EffectValue.Mode.Constant && value.constant == 1 ? one : many)}";

    private static string DescribeChange(NextCardCardEffect next) => next.repeats ? Texts.Get("wird wiederholt")
        : next.healsByAttack ? Texts.Get("heilt einen Helden um dessen Stärke")
        : next.bonus > 0 ? Texts.Format($"wird um {next.bonus} stärker") : Texts.Format($"bringt {GameText.GetActions(next.lightning)} mehr");
}
