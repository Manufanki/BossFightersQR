using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

// Turns a .po file into a normal text asset, which the game can read. Unity's own importer for .po
// files makes something that only the editor knows, so this one has to be chosen for each file
// ("Importer" in the inspector; "Texte einsammeln" does it too). The .meta file remembers it.
[ScriptedImporter(1, new string[0], new[] { "po" })]
public sealed class PoImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext context)
    {
        var text = new TextAsset(File.ReadAllText(context.assetPath));
        context.AddObjectToAsset("text", text);
        context.SetMainObject(text);
    }
}
