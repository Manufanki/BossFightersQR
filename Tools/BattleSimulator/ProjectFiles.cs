using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// The bosses and cards of the Unity project.
public sealed class ProjectFiles
{
    public IReadOnlyList<BossData> Bosses { get; }
    public SimulationCards Cards { get; }

    public ProjectFiles(string project)
    {
        string resources = Path.Combine(project, "Assets", "Resources");
        List<T> LoadAll<T>(string folder) where T : UnityEngine.ScriptableObject, new() =>
            Directory.GetFiles(Path.Combine(resources, folder), "*.asset", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal).Where(AssetLoader.IsAsset<T>).Select(AssetLoader.Load<T>).ToList();

        Bosses = LoadAll<BossData>("Bosses").Where(boss => boss.attacks.Count > 0 && boss.name != "NewBoss").ToList();
        Cards = new SimulationCards(LoadAll<CardData>("Cards"), LoadAll<HeroCardData>("HeroCards"), LoadAll<CurseCardData>("ReferenceCards"), new CardData());
    }
}
