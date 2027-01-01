using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// German names of everything the messages of a fight mention.
public static class GameText
{
    private static readonly CultureInfo German = new CultureInfo("") { NumberFormat = { NumberDecimalSeparator = ",", NegativeSign = "-" } };

    // Without needless decimals, e.g. "1,5" or "3".
    public static string GetNumber(decimal value) => value.ToString("0.##", German);

    public static string GetName(HeroType hero)
    {
        switch (hero)
        {
            case HeroType.Dwarf: return "Zwerg";
            case HeroType.Elf: return "Elf";
            case HeroType.Troll: return "Troll";
            case HeroType.Halfing: return "Halbling";
            default: return string.Empty;
        }
    }

    public static string GetName(ClassType heroClass)
    {
        switch (heroClass)
        {
            case ClassType.Warrior: return "Krieger";
            case ClassType.Mage: return "Magier";
            case ClassType.Rogue: return "Schurke";
            case ClassType.Druid: return "Druide";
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
            HeroType.Dwarf => "Zwergen",
            HeroType.Elf => "Elfen",
            HeroType.Halfing => "Halblings",
            _ => GetName(hero)
        };
        return $"{prefix}-{GetName(heroClass)}";
    }

    // Appends how many cards every hero holds, as far as their cards are known.
    public static string AddHandLimits(string text, IEnumerable<Player> players)
    {
        string limits = string.Join(", ", players.Where(player => player.HasKnownCards)
            .Select(player => $"{player.DisplayName} {player.HandLimit}"));
        return limits.Length > 0 ? $"{text}\nHandkarten: {limits}" : text;
    }

    public static string GetName(StatusEffectType type)
    {
        switch (type)
        {
            case StatusEffectType.Poison: return "Gift";
            case StatusEffectType.Panic: return "Panik";
            case StatusEffectType.Paralysis: return "Lähmung";
            case StatusEffectType.Fire: return "Feuer";
            case StatusEffectType.Slime: return "Schleim";
            case StatusEffectType.Curse: return "Fluch";
            default: return string.Empty;
        }
    }

    public static string GetTokens(int count, StatusEffectType type)
    {
        switch (type)
        {
            case StatusEffectType.Slime: return count == 1 ? "1 Schleimkarte" : $"{count} Schleimkarten";
            case StatusEffectType.Curse: return count == 1 ? "1 Fluch" : $"{count} Flüche";
            case StatusEffectType.Paralysis: return $"{count} Lähmungsmarker";
            default: return $"{count} {GetName(type)}marker";
        }
    }

    public static string GetShieldName(ShieldType type)
    {
        switch (type)
        {
            case ShieldType.Melee: return "Nahkampfschild";
            case ShieldType.Ranged: return "Fernkampfschild";
            default: return "Magieschild";
        }
    }

    // Completes a compound such as "Nahkampfschaden" or "Nahkampfangriff".
    public static string GetPrefix(DamageType type)
    {
        switch (type)
        {
            case DamageType.Melee: return "Nahkampf";
            case DamageType.Ranged: return "Fernkampf";
            case DamageType.Magic: return "Magie";
            case DamageType.Poison: return "Gift";
            default: return "Direkt";
        }
    }

    public static string GetCards(int count) => count == 1 ? "1 Karte" : $"{count} Karten";
    public static string GetActions(int count) => count == 1 ? "1 Aktion" : $"{count} Aktionen";

    public static string GetTitle(GamePhase phase)
    {
        string title = phase switch
        {
            GamePhase.Planning => "Der Boss plant",
            GamePhase.Shield => "Der Boss schützt sich",
            GamePhase.Action => "Ihr seid am Zug",
            GamePhase.Attack => "Der Boss greift an",
            GamePhase.Status => "Statuseffekte",
            GamePhase.DropCards => "Legt Karten ab",
            _ => "Zieht eure Karten"
        };
        return $"Phase {(int)phase + 1}:\n{title}";
    }
}
