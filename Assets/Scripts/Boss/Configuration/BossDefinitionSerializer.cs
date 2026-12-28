using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class BossDefinitionSerializer
{
    public static string ToJson(BossDefinition definition) =>
        JsonUtility.ToJson(definition, true);

    public static BossDefinition FromJson(string json)
    {
        BossDefinition definition = JsonUtility.FromJson<BossDefinition>(json);
        return Normalize(definition);
    }

    public static BossDefinition Clone(BossDefinition definition) =>
        definition == null ? null : FromJson(ToJson(definition));

    public static BossDefinition Normalize(BossDefinition definition)
    {
        if (definition == null)
            return null;
        if (definition.schemaVersion > BossDefinition.CurrentSchemaVersion)
            throw new InvalidDataException($"Boss schema {definition.schemaVersion} is newer than supported schema {BossDefinition.CurrentSchemaVersion}.");
        if (definition.schemaVersion <= 0)
            definition.schemaVersion = 1;
        if (string.IsNullOrWhiteSpace(definition.id))
            definition.id = Guid.NewGuid().ToString("N");
        definition.image ??= new BossImageDefinition();
        definition.attacks ??= new List<BossAttack>();
        definition.rules ??= new List<BossRuleDefinition>();
        foreach (BossRuleDefinition rule in definition.rules)
        {
            if (rule == null)
                continue;
            if (string.IsNullOrWhiteSpace(rule.id))
                rule.id = Guid.NewGuid().ToString("N");
            rule.condition ??= BossConditionDefinition.MatchAll();
            rule.effects ??= new List<BossEffectDefinition>();
            NormalizeCondition(rule.condition);
        }
        definition.schemaVersion = BossDefinition.CurrentSchemaVersion;
        return definition;
    }

    private static void NormalizeCondition(BossConditionDefinition condition)
    {
        if (condition == null)
            return;
        condition.children ??= new List<BossConditionDefinition>();
        foreach (BossConditionDefinition child in condition.children)
            NormalizeCondition(child);
    }

    public static Texture2D LoadImage(BossImageDefinition image)
    {
        if (image == null || string.IsNullOrWhiteSpace(image.relativePath))
            return null;

        try
        {
            string bossRoot = EnsureTrailingSeparator(Path.GetFullPath(Path.Combine(Application.persistentDataPath, "Bosses")));
            string fullPath = Path.GetFullPath(Path.Combine(bossRoot, image.relativePath));
            if (!fullPath.StartsWith(bossRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
                return null;

            var texture = new Texture2D(2, 2);
            if (texture.LoadImage(File.ReadAllBytes(fullPath), true))
                return texture;
            UnityEngine.Object.Destroy(texture);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not load boss image: {exception.Message}");
        }
        return null;
    }

    private static string EnsureTrailingSeparator(string path) =>
        path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? path
            : path + Path.DirectorySeparatorChar;
}