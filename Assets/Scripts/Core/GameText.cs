using System.Collections.Generic;
using System.Linq;

// Names of everything the messages of a fight mention.
public static class GameText
{
    // Without needless decimals, e.g. "1,5" or "3".
    public static string GetNumber(decimal value) => value.ToString("0.##", Texts.Numbers);

    public static string GetName(HeroType hero)
    {
        switch (hero)
        {
            case HeroType.Dwarf: return Texts.Get("Zwerg");
            case HeroType.Elf: return Texts.Get("Elf");
            case HeroType.Troll: return Texts.Get("Troll");
            case HeroType.Halfing: return Texts.Get("Halbling");
            default: return string.Empty;
        }
    }

    public static string GetName(ClassType heroClass)
    {
        switch (heroClass)
        {
            case ClassType.Warrior: return Texts.Get("Krieger");
            case ClassType.Mage: return Texts.Get("Magier");
            case ClassType.Rogue: return Texts.Get("Schurke");
            case ClassType.Druid: return Texts.Get("Druide");
            default: return string.Empty;
        }
    }

    // Hero and class in one word, e.g. "Zwergen-Druide". All means that it is unknown.
    public static string GetName(HeroType hero, ClassType heroClass)
    {
        if (hero == HeroType.All || heroClass == ClassType.All)
            return GetName(hero) + GetName(heroClass);

        string prefix = hero switch
        {
            HeroType.Dwarf => Texts.Get("Zwergen"),
            HeroType.Elf => Texts.Get("Elfen"),
            HeroType.Halfing => Texts.Get("Halblings"),
            _ => GetName(hero)
        };
        return Texts.Format($"{prefix}-{GetName(heroClass)}");
    }

    // Appends how many cards every hero holds, as far as their cards are known.
    public static string AddHandLimits(string text, IEnumerable<Player> players)
    {
        string limits = string.Join(", ", players.Where(player => player.HasKnownCards)
            .Select(player => $"{player.DisplayName} {player.HandLimit}"));
        return limits.Length > 0 ? Texts.Format($"{text}\nHandkarten: {limits}") : text;
    }

    public static string GetName(StatusEffectType type)
    {
        switch (type)
        {
            case StatusEffectType.Poison: return Texts.Get("Gift");
            case StatusEffectType.Panic: return Texts.Get("Panik");
            case StatusEffectType.Paralysis: return Texts.Get("Lähmung");
            case StatusEffectType.Fire: return Texts.Get("Feuer");
            case StatusEffectType.Slime: return Texts.Get("Schleim");
            case StatusEffectType.Curse: return Texts.Get("Fluch");
            default: return string.Empty;
        }
    }

    public static string GetTokens(int count, StatusEffectType type)
    {
        switch (type)
        {
            case StatusEffectType.Slime: return Texts.Count(count, "{0} Schleimkarte", "{0} Schleimkarten");
            case StatusEffectType.Curse: return Texts.Count(count, "{0} Fluch", "{0} Flüche");
            case StatusEffectType.Paralysis: return Texts.Count(count, "{0} Lähmungsmarker", "{0} Lähmungsmarker");
            default: return Texts.Count(count, "{0} {1}marker", "{0} {1}marker", GetTokenPrefix(type));
        }
    }

    // Completes a compound such as "Giftmarker".
    private static string GetTokenPrefix(StatusEffectType type)
    {
        switch (type)
        {
            case StatusEffectType.Poison: return Texts.In("marker", "Gift");
            case StatusEffectType.Panic: return Texts.In("marker", "Panik");
            case StatusEffectType.Fire: return Texts.In("marker", "Feuer");
            default: return string.Empty;
        }
    }

    public static string GetShieldName(ShieldType type)
    {
        switch (type)
        {
            case ShieldType.Melee: return Texts.Get("Nahkampfschild");
            case ShieldType.Ranged: return Texts.Get("Fernkampfschild");
            default: return Texts.Get("Magieschild");
        }
    }

    // Completes a compound such as "Nahkampfschaden" or "Nahkampfangriff".
    public static string GetPrefix(DamageType type)
    {
        switch (type)
        {
            case DamageType.Melee: return Texts.In("angriff", "Nahkampf");
            case DamageType.Ranged: return Texts.In("angriff", "Fernkampf");
            case DamageType.Magic: return Texts.In("angriff", "Magie");
            case DamageType.Poison: return Texts.In("angriff", "Gift");
            default: return Texts.In("angriff", "Direkt");
        }
    }

    public static string GetCards(int count) => Texts.Count(count, "{0} Karte", "{0} Karten");
    public static string GetActions(int count) => Texts.Count(count, "{0} Aktion", "{0} Aktionen");

    public static string GetTitle(GamePhase phase)
    {
        string title = phase switch
        {
            GamePhase.Planning => Texts.Get("Der Boss plant"),
            GamePhase.Shield => Texts.Get("Der Boss schützt sich"),
            GamePhase.Action => Texts.Get("Ihr seid am Zug"),
            GamePhase.Attack => Texts.Get("Der Boss greift an"),
            GamePhase.Status => Texts.Get("Statuseffekte"),
            GamePhase.DropCards => Texts.Get("Legt Karten ab"),
            _ => Texts.Get("Zieht eure Karten")
        };
        return Texts.Format($"Phase {(int)phase + 1}:\n{title}");
    }
}
