// German names of everything the messages of a fight mention.
public static class GameText
{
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

    public static string GetName(StatusEffectType type) => type == StatusEffectType.Poison ? "Gift" : type.ToString();

    public static string GetTokens(int count, StatusEffectType type) => $"{count} {GetName(type)}marker";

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
