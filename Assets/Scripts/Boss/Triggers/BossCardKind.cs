using System.Linq;

// What a boss can react to on a card. Assets store the numbers, so new kinds go to the end.
public enum BossCardKind
{
    Any,
    Attack,
    Support,
    Protection,
    Healing,
    ExtraAction,
    DrawCards,
    RemoveStatus,
    Item
}

public static class BossCardKindExtensions
{
    public static bool Fits(this BossCardKind kind, CardData card, DamageType type = DamageType.None)
    {
        switch (kind)
        {
            case BossCardKind.Attack: return card.Contains(CardKind.Attack, type);
            case BossCardKind.Support: return card.Contains(CardKind.Support, type);
            case BossCardKind.Protection: return card.Contains(CardKind.Protection);
            case BossCardKind.Healing: return card.effects.OfType<HealCardEffect>().Any(heal => !heal.healing.IsNegative);
            case BossCardKind.ExtraAction:
                return card.effects.Any(effect => effect is LightningCardEffect
                    || effect is ExtraTurnCardEffect turn && turn.targetMode == TargetMode.ActivePlayer);
            case BossCardKind.DrawCards: return card.effects.OfType<DrawCardEffect>().Any(draw => !draw.cardsToDraw.IsNegative);
            case BossCardKind.RemoveStatus: return card.effects.Any(effect => effect is RemoveStatusCardEffect);
            case BossCardKind.Item: return card.isItem;
            default: return true;
        }
    }
}
