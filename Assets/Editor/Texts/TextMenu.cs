using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// "BossFightersQR > Texte einsammeln" brings the translation file up to date: new texts are added
// without a translation, changed ones are marked for review, unused ones are removed.
public static class TextMenu
{
    private static string Project => Path.GetDirectoryName(Application.dataPath);

    [MenuItem("BossFightersQR/Texte einsammeln")]
    public static void UpdateEnglish()
    {
        string path = Path.Combine(Project, TextCollector.English);
        PoFile updated = Collect().Update(PoFile.Read(File.ReadAllText(path)));
        File.WriteAllText(path, updated.Write());
        UsePoImporter();
        AssetDatabase.ImportAsset(TextCollector.English);
        Debug.Log($"[TextMenu] {updated.Entries.Count} Texte, davon {updated.Entries.Count(entry => !entry.IsDone)} ohne fertige Übersetzung. Zum Übersetzen {TextCollector.English} mit Poedit öffnen.");
    }

    // Unity has its own importer for .po files, whose result no build can read.
    private static void UsePoImporter()
    {
        if (AssetDatabase.GetImporterOverride(TextCollector.English) != typeof(PoImporter))
            AssetDatabase.SetImporterOverride<PoImporter>(TextCollector.English);
    }

    public static TextCollector Collect()
    {
        var collector = new TextCollector(Project);
        collector.AddCode();
        collector.AddScreens();
        collector.AddCampaigns(Load<CampaignData>());
        collector.AddBosses(Load<BossData>());
        collector.AddCards(Load<CardData>());
        collector.AddHeroCards(Load<HeroCardData>());
        collector.AddCurses(Load<CurseCardData>());
        return collector;
    }

    private static IEnumerable<T> Load<T>() where T : Object => AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets/Resources" })
        .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, System.StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<T>);
}
