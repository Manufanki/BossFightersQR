using System.Collections.Generic;

// How heroes, classes and difficulties are named and drawn in the menu. The pictures are USS
// classes in MenuArt.uss.
public static class HeroCatalog
{
    public static readonly IReadOnlyList<HeroType> Heroes = new[] { HeroType.Dwarf, HeroType.Elf, HeroType.Troll, HeroType.Halfing };
    public static readonly IReadOnlyList<ClassType> Classes = new[] { ClassType.Warrior, ClassType.Mage, ClassType.Rogue, ClassType.Druid };

    public static string GetArtClass(HeroType hero) => $"art-hero-{hero.ToString().ToLowerInvariant()}";
    public static string GetArtClass(ClassType heroClass) => $"art-class-{heroClass.ToString().ToLowerInvariant()}";
    public static string GetArtClass(StatusEffectType type) => $"art-status-{type.ToString().ToLowerInvariant()}";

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

    public static string GetName(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Beginner: return "Anfänger";
            case Difficulty.Professional: return "Profis";
            case Difficulty.Insane: return "Wahnsinn";
            default: return "Fortgeschrittene";
        }
    }
}
