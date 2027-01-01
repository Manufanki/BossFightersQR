using System;
using System.Collections.Generic;

// Every effect the players can put on a card of their own. The sentence is also the text on the card.
public static class CardBlocks
{
    private const string Attacks = "Angriff";
    private const string Help = "Schutz und Leben";
    private const string Cards = "Karten und Aktionen";
    private const string Next = "Nächste Karten";
    private const string Boss = "Boss schwächen";
    private const string Special = "Besonderes";

    public static readonly IReadOnlyList<BossBlock> All = new[]
    {
        new BossBlock("attack", typeof(AttackCardEffect), Attacks, "Angriff", "art-type-melee", "{damageType}-Angriff {damage}"),
        new BossBlock("support", typeof(SupportCardEffect), Attacks, "Verstärkung", "art-attack-plus", "{damageType}-Verstärkung {damage}"),
        new BossBlock("repeatAttack", typeof(RepeatLastAttackCardEffect), Attacks, "Letzten Angriff wiederholen", "art-effect-repeat", "Die zuletzt gespielte Karte mit einem Angriff wird wiederholt"),

        new BossBlock("protect", typeof(ProtectionCardEffect), Help, "Schutz", "art-effect-protection", "Schutz {protection} für {targetMode}"),
        new BossBlock("healHero", typeof(HealCardEffect), Help, "Leben zurück oder verlieren", "art-heart", "{healing} Leben für {targetMode}"),
        new BossBlock("removeStatus", typeof(RemoveStatusCardEffect), Help, "Statusmarken entfernen", "art-effect-cleanse", "Bis zu {tokensToRemove} Statusmarken weniger für {targetMode}"),
        new BossBlock("removeCurse", typeof(RemoveCurseCardEffect), Help, "Fluch entfernen", "art-effect-cleanse", "Ein Held deiner Wahl verliert einen Fluch"),
        new BossBlock("redirect", typeof(RedirectAttackCardEffect), Help, "Angriff auf sich nehmen", "art-claw", "Du übernimmst den Angriff auf einen anderen Helden, dein eigener entfällt"),
        new BossBlock("ward", typeof(WardCardEffect), Help, "Karte zum Aufheben", "art-effect-protection", "Lege diese Karte neben deinen Helden. Wirf sie ab, um {ward} zu verhindern"),

        new BossBlock("draw", typeof(DrawCardEffect), Cards, "Karten ziehen oder zurücklegen", "art-effect-draw", "Karten ziehen: {cardsToDraw}, für {targetMode}"),
        new BossBlock("lightning", typeof(LightningCardEffect), Cards, "Weitere Aktionen", "art-effect-lightning", "Weitere Aktionen für dich: {additionalActions}"),
        new BossBlock("turn", typeof(ExtraTurnCardEffect), Cards, "Sofort an der Reihe", "art-effect-turn", "Sofort 1 Aktion für {targetMode}"),
        new BossBlock("fromPile", typeof(PlayFromPileCardEffect), Cards, "Vom Stapel spielen", "art-effect-pile", "Oberste Karten des Nachziehstapels sofort spielen: {cards}, für {targetMode}"),

        new BossBlock("boost", typeof(AttackBoostCardEffect), Next, "Eigener nächster Angriff", "art-effect-next", "Dein nächster Angriff macht {boost} Schaden mehr"),
        new BossBlock("nextCard", typeof(NextCardCardEffect), Next, "Nächste gespielte Karte", "art-effect-next", "Nächste Karte mit {kind}[ ({damageType})]"),

        new BossBlock("weakenNext", typeof(WeakenNextAttacksCardEffect), Boss, "Angriffe schwächen", "art-claw", "Nächste Runde: alle Angriffe des Bosses minus {amount}"),
        new BossBlock("cleanse", typeof(CleanseAttackCardEffect), Boss, "Zusatzeffekt entfernen", "art-effect-cleanse", "Kein Zusatzeffekt beim Angriff auf {targetMode}"),
        new BossBlock("prevent", typeof(PreventAbilityCardEffect), Boss, "Zeit-Fähigkeit verhindern", "art-hourglass", "Die nächste Zeit-Fähigkeit des Bosses fällt aus"),
        new BossBlock("strike", typeof(ShieldStrikeCardEffect), Boss, "Boss-Schild senken", "art-shield-cracked", "Ein Boss-Schild deiner Wahl minus {damage}"),
        new BossBlock("poisonNow", typeof(PoisonBurstCardEffect), Boss, "Gift wirkt sofort", "art-status-poison", "Das Gift des Bosses wirkt sofort, Anzahl: {times}"),
        new BossBlock("poisonMore", typeof(PoisonBoostCardEffect), Boss, "Gift verstärken", "art-status-poison", "Jeder Giftmarker des Bosses wirkt ab sofort um {damagePerToken} stärker"),

        new BossBlock("condition", typeof(ConditionCardEffect), Special, "Bedingung", "art-gem", "Das Folgende gilt nur, wenn {condition} mindestens {minimum} ist"),
        new BossBlock("token", typeof(TakeTokenCardEffect), Special, "Statusmarke nehmen", "art-status-panic", "Du nimmst dir 1 Statusmarke deiner Wahl"),
        new BossBlock("text", typeof(SpecialCardEffect), Special, "Eigene Anweisung", "art-effect-special", "{description}")
    };

    // A new effect does something right away.
    public static void Prepare(CardEffect effect)
    {
        var usual = new EffectValue { constant = 2 };
        switch (effect)
        {
            case AttackCardEffect attack: attack.damage = usual; break;
            case SupportCardEffect support: support.damage = usual; break;
            case ProtectionCardEffect protection: protection.protection = usual; break;
            case HealCardEffect heal: heal.healing = usual; break;
            case RemoveStatusCardEffect remove: remove.tokensToRemove = new EffectValue { constant = 1 }; break;
            case DrawCardEffect draw: draw.cardsToDraw = new EffectValue { constant = 1 }; break;
            case AttackBoostCardEffect boost: boost.boost = usual; break;
            case ShieldStrikeCardEffect strike: strike.damage = usual; break;
            case NextCardCardEffect next: next.bonus = 2; break;
            case ConditionCardEffect condition: condition.minimum = 10; break;
        }
    }

    // Only these two may also take something away.
    public static bool MayBeNegative(object effect) => effect is HealCardEffect || effect is DrawCardEffect;

    // Some effects only know some of the choices.
    public static bool IsAllowed(object effect, Enum choice)
    {
        switch (choice)
        {
            case TargetMode mode when effect is ProtectionCardEffect || effect is CleanseAttackCardEffect: return mode == TargetMode.OnePlayer || mode == TargetMode.PreviousTarget;
            case TargetMode mode when effect is ExtraTurnCardEffect: return mode == TargetMode.ActivePlayer || mode == TargetMode.OnePlayer || mode == TargetMode.PreviousTarget;
            case TargetMode mode when effect is PlayFromPileCardEffect: return mode == TargetMode.ActivePlayer || mode == TargetMode.OnePlayer;
            case DamageType type when effect is AttackCardEffect: return type != DamageType.None;
            case DamageType type when effect is SupportCardEffect: return type.IsAttack();
            case DamageType type when effect is NextCardCardEffect: return type.IsAttack() || type == DamageType.None;
            case CardKind kind: return kind == CardKind.Attack || kind == CardKind.Protection;
            default: return true;
        }
    }
}
