using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// The bosses and cards of the Unity project.
public sealed class ProjectFiles
{
    public IReadOnlyList<BossData> Bosses { get; }
    public SimulationCards Cards { get; }

    // Every text in the assets, for the translations.
    public void AddTexts(TextCollector texts)
    {
        texts.AddCampaigns(LoadAll<CampaignData>("Campaigns"));
        texts.AddBosses(LoadAll<BossData>("Bosses"));
        texts.AddCards(LoadAll<CardData>("Cards"));
        texts.AddHeroCards(LoadAll<HeroCardData>("HeroCards"));
        texts.AddCurses(LoadAll<CurseCardData>("ReferenceCards"));
    }

    private readonly string _resources;

    private List<T> LoadAll<T>(string folder) where T : UnityEngine.ScriptableObject, new() =>
        Directory.GetFiles(Path.Combine(_resources, folder), "*.asset", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal).Where(AssetLoader.IsAsset<T>).Select(AssetLoader.Load<T>).ToList();

    public ProjectFiles(string project)
    {
        _resources = Path.Combine(project, "Assets", "Resources");
        Bosses = LoadAll<BossData>("Bosses").Where(boss => boss.attacks.Count > 0 && boss.name != "NewBoss").ToList();
        Cards = new SimulationCards(LoadAll<CardData>("Cards"), LoadAll<HeroCardData>("HeroCards"), LoadAll<CurseCardData>("ReferenceCards"), new CardData());
    }
}
