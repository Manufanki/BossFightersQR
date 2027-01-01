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

    public static string GetName(HeroType hero) => GameText.GetName(hero);
    public static string GetName(ClassType heroClass) => GameText.GetName(heroClass);

    public static string GetName(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Beginner: return Texts.Get("Anfänger");
            case Difficulty.Professional: return Texts.Get("Profis");
            case Difficulty.Insane: return Texts.Get("Wahnsinn");
            default: return Texts.Get("Fortgeschrittene");
        }
    }
}
