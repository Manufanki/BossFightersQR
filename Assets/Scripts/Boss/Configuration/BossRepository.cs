using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class BossRepository
{
    private readonly string _rootPath;

    public BossRepository(string rootPath = null)
    {
        _rootPath = rootPath ?? Path.Combine(Application.persistentDataPath, "Bosses");
    }

    public IReadOnlyList<BossDefinition> LoadAll()
    {
        var definitions = new List<BossDefinition>();
        if (!Directory.Exists(_rootPath))
            return definitions;

        foreach (string path in Directory.GetFiles(_rootPath, "*.json"))
        {
            try
            {
                BossDefinition definition = BossDefinitionSerializer.FromJson(File.ReadAllText(path));
                if (BossDefinitionValidator.Validate(definition).Count == 0)
                    definitions.Add(definition);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not load boss '{path}': {exception.Message}");
            }
        }
        return definitions;
    }

    public bool TrySave(BossDefinition definition, out string error, bool syncFileSystem = true)
    {
        List<string> errors = BossDefinitionValidator.Validate(definition);
        if (errors.Count > 0)
        {
            error = string.Join("\n", errors);
            return false;
        }

        try
        {
            Directory.CreateDirectory(_rootPath);
            string path = GetDefinitionPath(definition.id);
            string temporaryPath = path + ".tmp";
            File.WriteAllText(temporaryPath, BossDefinitionSerializer.ToJson(definition));
            if (File.Exists(path))
                File.Delete(path);
            File.Move(temporaryPath, path);
            if (syncFileSystem)
                WebGLFileSystem.Sync();
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    public bool TryDelete(string id, out string error)
    {
        try
        {
            string path = GetDefinitionPath(id);
            if (File.Exists(path))
                File.Delete(path);
            WebGLFileSystem.Sync();
            error = null;
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private string GetDefinitionPath(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id != Path.GetFileName(id))
            throw new ArgumentException("Boss ID contains invalid path characters.", nameof(id));
        return Path.Combine(_rootPath, id + ".json");
    }
}