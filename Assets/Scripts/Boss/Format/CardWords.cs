using System.Linq;

// The text of a card, written from its effects.
public static class CardWords
{
    private const string Leaves = "Entferne diese Karte für den restlichen Bosskampf aus dem Spiel.";

    public static string Describe(CardData card)
    {
        string text = string.Join("\n", card.effects.Where(effect => effect != null).Select(Describe));
        // Some instructions say so themselves.
        return card.leavesFight && !text.Contains("restlichen Bosskampf") ? $"{text}\n{Leaves}" : text;
    }

    public static string Describe(CardEffect effect)
    {
        string text = GetText(effect);
        return text.EndsWith(".") || text.EndsWith("!") ? text : text + ".";
    }

    private static string GetText(CardEffect effect)
    {
        switch (effect)
        {
            case AttackCardEffect attack:
                string damage = BossWords.Describe(attack.damage);
                string hit = attack.damageType == DamageType.Poison ? $"Der Boss erhält {damage} Gift"
                    : attack.damageType == DamageType.True ? $"Der Boss verliert sofort {damage} Leben" : BossWords.Describe(attack, null);
                return attack.ignoresShieldEffect ? $"{hit}. Dies löst den Effekt des Boss-Schilds nicht aus" : hit;
            case ProtectionCardEffect protection when protection.targetMode == TargetMode.OnePlayer:
                return $"Schutz {BossWords.Describe(protection.protection)}";
            case HealCardEffect heal:
                return heal.healing.IsNegative ? $"{GetHero(heal.targetMode, "verlierst", "verliert", "verlieren")} {-heal.healing.constant} Leben"
                    : $"{GetHero(heal.targetMode, "erhältst", "erhält", "erhalten")} {BossWords.Describe(heal.healing)} Leben";
            case RemoveStatusCardEffect remove:
                return $"{GetHero(remove.targetMode, "verlierst", "verliert", "verlieren")} {Count(remove.tokensToRemove, "Statusmarke", "Statusmarken")}";
            case DrawCardEffect draw:
                return draw.cardsToDraw.IsNegative
                    ? $"{GetHero(draw.targetMode, "legst", "legt", "legen")} {Count(new EffectValue { constant = -draw.cardsToDraw.constant }, "Handkarte", "Handkarten")} auf den Nachziehstapel"
                    : $"{GetHero(draw.targetMode, "ziehst", "zieht", "ziehen")} {Count(draw.cardsToDraw, "Karte", "Karten")}";
            case ExtraTurnCardEffect turn:
                return $"{GetHero(turn.targetMode, "darfst", "darf", "dürfen")} sofort 1 Aktion ausführen";
            case LightningCardEffect lightning:
                return $"Führe {lightning.additionalActions} weitere {(lightning.additionalActions == 1 ? "Aktion" : "Aktionen")} aus";
            case PlayFromPileCardEffect pile:
                string cards = pile.cards == 1 ? "die oberste Karte" : $"die obersten {pile.cards} Karten";
                return $"{GetHero(pile.targetMode, "spielst", "spielt", "spielen")} sofort {cards} vom Nachziehstapel{(pile.ignoresLightning ? ". Blitze darauf zählen nicht" : string.Empty)}";
            case NextCardCardEffect next:
                return $"{BossWords.Describe(next, null)} {DescribeChange(next)}";
            case ShieldStrikeCardEffect strike:
                string text = $"Senke einen Boss-Schild deiner Wahl um {BossWords.Describe(strike.damage)}";
                if (strike.suppressShieldTrigger)
                    text += ". Dies löst seinen Effekt nicht aus";
                return strike.poisonOnBreak.mode != EffectValue.Mode.Constant || strike.poisonOnBreak.constant > 0
                    ? $"{text}. Zerbricht er, erhält der Boss {BossWords.Describe(strike.poisonOnBreak)} Gift" : text;
            case PoisonBurstCardEffect burst:
                return $"Das Gift des Bosses wirkt sofort{(burst.times == 1 ? string.Empty : $" {burst.times}-mal")}{(burst.removesTokens ? ". Danach verliert er alle Giftmarker" : string.Empty)}";
            default:
                return BossWords.Describe(effect, null);
        }
    }

    private static string GetHero(TargetMode mode, string you, string one, string many)
    {
        switch (mode)
        {
            case TargetMode.ActivePlayer: return $"Du {you}";
            case TargetMode.OnePlayer: return $"Ein Held deiner Wahl {one}";
            case TargetMode.TwoPlayers: return $"Zwei Helden deiner Wahl {many} je";
            case TargetMode.AllPlayers: return $"Alle Helden {many} je";
            default: return $"Derselbe Held {one}";
        }
    }

    private static string Count(EffectValue value, string one, string many) =>
        $"{BossWords.Describe(value)} {(value.mode == EffectValue.Mode.Constant && value.constant == 1 ? one : many)}";

    private static string DescribeChange(NextCardCardEffect next) => next.repeats ? "wird wiederholt"
        : next.healsByAttack ? "heilt einen Helden um dessen Stärke"
        : next.bonus > 0 ? $"wird um {next.bonus} stärker" : $"bringt {GameText.GetActions(next.lightning)} mehr";
}
