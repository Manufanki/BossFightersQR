using System.Collections.Generic;

// How an effect is shown on a card: a picture (MenuArt.uss) and a number or sign.
public readonly struct CardSymbol
{
    public readonly string ArtClass;
    public readonly string Text;

    // Supports have the picture of the attack with a plus.
    public readonly bool IsSupport;

    private CardSymbol(string artClass, string text = "", bool isSupport = false)
    {
        ArtClass = artClass;
        Text = text;
        IsSupport = isSupport;
    }

    public static IEnumerable<CardSymbol> GetAll(CardData card)
    {
        foreach (CardEffect effect in card.effects)
            yield return Get(effect);
    }

    // Effects without their own picture show the star, which means: read the text.
    private static CardSymbol Get(CardEffect effect)
    {
        switch (effect)
        {
            case AttackCardEffect attack: return new CardSymbol(GetArt(attack.damageType), Describe(attack.damage));
            case SupportCardEffect support: return new CardSymbol(GetArt(support.damageType), Describe(support.damage), true);
            case ProtectionCardEffect protection: return new CardSymbol("art-effect-protection", Describe(protection.protection));
            case HealCardEffect heal: return new CardSymbol("art-heart", (heal.healing.IsNegative ? string.Empty : "+") + Describe(heal.healing));
            case DrawCardEffect draw: return new CardSymbol("art-effect-draw", Describe(draw.cardsToDraw));
            case LightningCardEffect lightning: return new CardSymbol("art-effect-lightning", lightning.additionalActions > 1 ? lightning.additionalActions.ToString() : string.Empty);
            case ExtraTurnCardEffect _: return new CardSymbol("art-effect-turn");
            case ShieldStrikeCardEffect strike: return new CardSymbol("art-shield-cracked", Describe(strike.damage));
            case RemoveStatusCardEffect remove: return new CardSymbol("art-effect-cleanse", Describe(remove.tokensToRemove));
            case CleanseAttackCardEffect _:
            case RemoveCurseCardEffect _: return new CardSymbol("art-effect-cleanse");
            case PlayFromPileCardEffect play: return new CardSymbol("art-effect-pile", play.cards > 1 ? play.cards.ToString() : string.Empty);
            case NextCardCardEffect next: return new CardSymbol("art-effect-next", next.bonus > 0 ? $"+{next.bonus}" : string.Empty);
            case AttackBoostCardEffect boost: return new CardSymbol("art-effect-next", $"+{Describe(boost.boost)}");
            case RepeatLastAttackCardEffect _: return new CardSymbol("art-effect-repeat");
            case PoisonBurstCardEffect _:
            case PoisonBoostCardEffect _: return new CardSymbol("art-status-poison");
            case WeakenNextAttacksCardEffect weaken: return new CardSymbol("art-claw", $"−{weaken.amount}");
            case RedirectAttackCardEffect _: return new CardSymbol("art-claw");
            default: return new CardSymbol("art-effect-special");
        }
    }

    private static string GetArt(DamageType type) =>
        type.IsAttack() ? $"art-type-{type.ToString().ToLowerInvariant()}" : type == DamageType.Poison ? "art-status-poison" : "art-skull";

    private static string Describe(EffectValue value)
    {
        switch (value.mode)
        {
            case EffectValue.Mode.CurrentRound: return "R";
            case EffectValue.Mode.RandomRange: return $"{value.min}–{value.max}";
            case EffectValue.Mode.BossAttackAgainstPlayer: return "?";
            default: return value.constant.ToString().Replace('-', '−');
        }
    }
}
