using System.IO;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BossDefinitionAsset))]
public class BossDefinitionAssetEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawDefaultInspector();
        serializedObject.ApplyModifiedProperties();

        var asset = (BossDefinitionAsset)target;
        foreach (string error in BossDefinitionValidator.Validate(asset.definition))
            EditorGUILayout.HelpBox(error, MessageType.Error);

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Export JSON"))
            ExportJson(asset);
        if (GUILayout.Button("Import JSON"))
            ImportJson(asset);
        EditorGUILayout.EndHorizontal();
    }

    private static void ExportJson(BossDefinitionAsset asset)
    {
        string path = EditorUtility.SaveFilePanel("Export Boss JSON", string.Empty,
            string.IsNullOrWhiteSpace(asset.definition?.displayName) ? "boss" : asset.definition.displayName, "json");
        if (!string.IsNullOrEmpty(path))
            File.WriteAllText(path, BossDefinitionSerializer.ToJson(asset.definition));
    }

    private static void ImportJson(BossDefinitionAsset asset)
    {
        string path = EditorUtility.OpenFilePanel("Import Boss JSON", string.Empty, "json");
        if (string.IsNullOrEmpty(path))
            return;

        BossDefinition definition = BossDefinitionSerializer.FromJson(File.ReadAllText(path));
        if (BossDefinitionValidator.Validate(definition).Count > 0)
        {
            EditorUtility.DisplayDialog("Invalid Boss", "The JSON contains validation errors.", "OK");
            return;
        }

        Undo.RecordObject(asset, "Import Boss Definition");
        asset.definition = definition;
        EditorUtility.SetDirty(asset);
    }
}