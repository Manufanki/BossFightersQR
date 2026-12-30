using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using YamlDotNet.RepresentationModel;

// Reads the assets of the Unity project directly, so changes to cards and bosses count at once.
public static class AssetLoader
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    // What the game leaves to the players at the table is carried out by these classes instead.
    private static readonly Dictionary<string, Type> Replacements = new Dictionary<string, Type>
    {
        [nameof(DrawCardEffect)] = typeof(TableDrawCardEffect),
        [nameof(SpecialCardEffect)] = typeof(TableSpecialCardEffect),
        [nameof(BossCardsEffect)] = typeof(TableBossCardsEffect),
        [nameof(BossStatusPlayersEffect)] = typeof(TableBossStatusPlayersEffect)
    };

    public static T Load<T>(string path) where T : ScriptableObject, new()
    {
        // Unity's own header lines are no standard YAML.
        string text = string.Join("\n", File.ReadAllLines(path).Where(line => !line.StartsWith('%') && !line.StartsWith("---")));
        var stream = new YamlStream();
        stream.Load(new StringReader(text));
        var root = (YamlMappingNode)Get((YamlMappingNode)stream.Documents[0].RootNode, "MonoBehaviour");

        var references = new Dictionary<string, YamlMappingNode>();
        if (Get(root, "references") is YamlMappingNode all && Get(all, "RefIds") is YamlSequenceNode ids)
            foreach (YamlMappingNode entry in ids.Cast<YamlMappingNode>())
                references[Text(Get(entry, "rid"))] = entry;

        var asset = new T { name = Path.GetFileNameWithoutExtension(path) };
        Fill(asset, root, references);
        return asset;
    }

    public static bool IsAsset<T>(string path) => File.ReadLines(path).Any(line => line.TrimEnd().EndsWith("::" + typeof(T).Name));

    private static YamlNode Get(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out YamlNode value) ? value : null;

    private static string Text(YamlNode node) => ((YamlScalarNode)node).Value ?? string.Empty;

    private static void Fill(object target, YamlMappingNode node, Dictionary<string, YamlMappingNode> references)
    {
        for (Type type = target.GetType(); type != null && type != typeof(ScriptableObject) && type != typeof(object); type = type.BaseType)
            foreach (FieldInfo field in type.GetFields(Fields | BindingFlags.DeclaredOnly))
                if (field.FieldType != typeof(Texture2D) && Get(node, field.Name) is YamlNode value)
                    field.SetValue(target, Convert(value, field.FieldType, references));
    }

    private static object Convert(YamlNode node, Type type, Dictionary<string, YamlMappingNode> references)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            return ConvertList(node, type, references);
        if (type == typeof(string))
            return Text(node);
        if (type == typeof(bool))
            return Text(node) == "1";
        if (type == typeof(int))
            return Number(Text(node));
        if (type.IsEnum)
            return Enum.ToObject(type, Number(Text(node)));

        var map = (YamlMappingNode)node;
        if (Get(map, "rid") is YamlNode rid)
        {
            if (!references.TryGetValue(Text(rid), out YamlMappingNode entry))
                return null;
            string name = Text(Get((YamlMappingNode)Get(entry, "type"), "class"));
            if (name.Length == 0)
                return null;
            type = Replacements.TryGetValue(name, out Type replacement) ? replacement
                : typeof(AssetLoader).Assembly.GetType(name) ?? throw new InvalidDataException($"Unknown class {name}");
            map = Get(entry, "data") as YamlMappingNode ?? new YamlMappingNode();
        }
        object result = Activator.CreateInstance(type);
        Fill(result, map, references);
        return result;
    }

    private static object ConvertList(YamlNode node, Type type, Dictionary<string, YamlMappingNode> references)
    {
        Type item = type.GetGenericArguments()[0];
        var list = (IList)Activator.CreateInstance(type);
        if (node is YamlSequenceNode sequence)
        {
            foreach (YamlNode child in sequence)
                list.Add(Convert(child, item, references));
            return list;
        }

        // Unity writes lists of numbers as bytes, e.g. 0100000004000000.
        string bytes = Text(node);
        for (int i = 0; i + 8 <= bytes.Length; i += 8)
        {
            int number = BitConverter.ToInt32(System.Convert.FromHexString(bytes.AsSpan(i, 8)));
            list.Add(item.IsEnum ? Enum.ToObject(item, number) : number);
        }
        return list;
    }

    private static int Number(string text) => text.Length == 0 ? 0 : int.Parse(text, CultureInfo.InvariantCulture);
}
