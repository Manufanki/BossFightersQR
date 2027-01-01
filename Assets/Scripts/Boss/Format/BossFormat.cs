using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// A boss or a card as text, for saving and sharing it outside of Unity. Building blocks are stored under the
// fixed id from BossBlocks, all other fields under their name in the code. Renaming a field or an
// enum value therefore needs a new version and a step in Upgrade. Pictures are not part of it.
public static class BossFormat
{
    public const int Version = 1;
    private const string VersionKey = "version";
    private const string KindKey = "block";

    private static readonly Dictionary<Type, FieldInfo[]> KnownFields = new Dictionary<Type, FieldInfo[]>();

    public static string Write(ScriptableObject boss)
    {
        var entries = new Dictionary<string, object> { [VersionKey] = Version };
        WriteFields(boss, entries);
        return Json.Write(entries);
    }

    // Fills the boss or card. Throws a FormatException if the text is nothing this version understands.
    public static void Read(string text, ScriptableObject boss)
    {
        if (!(Json.Read(text) is Dictionary<string, object> entries) || !entries.TryGetValue(VersionKey, out object version) || !(version is double number))
            throw new FormatException("This is no boss or card.");
        if (number > Version)
            throw new FormatException("This needs a newer version of the game.");
        ReadFields(boss, entries);
    }

    public static BossData Read(string text)
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        Read(text, boss);
        return boss;
    }

    // An independent copy of a building block or any other part of a boss.
    public static T Copy<T>(T part) => (T)ToValue(Json.Read(Json.Write(ToJson(part, typeof(T)))), typeof(T), null);

    // Everything an editor can change about an object, in the order of the code. Base classes first.
    public static IReadOnlyList<FieldInfo> GetFields(Type type)
    {
        if (KnownFields.TryGetValue(type, out FieldInfo[] known))
            return known;

        var fields = new List<FieldInfo>();
        for (Type level = type; level != null && level != typeof(object) && level != typeof(ScriptableObject); level = level.BaseType)
            fields.InsertRange(0, level.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(field => field.FieldType != typeof(Texture2D) && !field.IsInitOnly));
        return KnownFields[type] = fields.ToArray();
    }

    // Structs start with nothing but zeros, so zeros need no mention.
    private static void WriteFields(object source, IDictionary<string, object> entries)
    {
        bool skipsZeros = source is ValueType;
        foreach (FieldInfo field in GetFields(source.GetType()))
        {
            object value = field.GetValue(source);
            if (skipsZeros && (value == null || value is string text && text.Length == 0 || IsZero(value)))
                continue;
            object json = ToJson(value, field.FieldType);
            if (!skipsZeros || !(json is IDictionary<string, object> inner) || inner.Count > 0)
                entries[field.Name] = json;
        }
    }

    private static bool IsZero(object value) =>
        (value is Enum || value.GetType().IsPrimitive) && value.Equals(Activator.CreateInstance(value.GetType()));

    private static object ToJson(object value, Type type)
    {
        switch (value)
        {
            case null: return type == typeof(string) ? string.Empty : null;
            case string _: case bool _: case int _: case float _: return value;
            case Enum choice: return choice.ToString();
            // Most values are plain numbers.
            case BossEffectValue number when number.IsPlain: return number.constant;
            case IList list:
                Type item = type.GetGenericArguments()[0];
                return list.Cast<object>().Select(entry => ToJson(entry, item)).ToList();
        }

        var entries = new Dictionary<string, object>();
        if (BossBlocks.Find(value.GetType()) is BossBlock block)
            entries[KindKey] = block.Id;
        WriteFields(value, entries);
        return entries;
    }

    // Fields the text does not mention keep their usual value, so older bosses still work.
    private static void ReadFields(object target, IReadOnlyDictionary<string, object> entries)
    {
        foreach (FieldInfo field in GetFields(target.GetType()))
            if (entries.TryGetValue(field.Name, out object value))
                field.SetValue(target, ToValue(value, field.FieldType, field.GetValue(target)));
    }

    private static object ToValue(object json, Type type, object usual)
    {
        if (type == typeof(string))
            return json as string ?? string.Empty;
        if (type == typeof(bool))
            return json is bool truth ? truth : throw Wrong(json, type);
        if (type == typeof(int))
            return json is double whole ? (int)Math.Max(-BossNumber.Most, Math.Min(BossNumber.Most, whole)) : throw Wrong(json, type);
        if (type == typeof(float))
            return json is double number ? (float)Math.Max(-BossNumber.Most, Math.Min(BossNumber.Most, number)) : throw Wrong(json, type);
        if (type.IsEnum)
            return ToEnum(json as string, type) ?? throw Wrong(json, type);
        if (type == typeof(BossEffectValue) && json is double constant)
            return new BossEffectValue { constant = (float)ToValue(constant, typeof(float), null) };

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
        {
            var list = (IList)Activator.CreateInstance(type);
            Type item = type.GetGenericArguments()[0];
            foreach (object entry in json as List<object> ?? throw Wrong(json, type))
                list.Add(ToValue(entry, item, null));
            return list;
        }

        if (json == null)
            return type.IsValueType ? Activator.CreateInstance(type) : type.IsAbstract ? null : usual;
        if (!(json is Dictionary<string, object> entries))
            throw Wrong(json, type);
        if (type.IsAbstract)
        {
            BossBlock block = entries.TryGetValue(KindKey, out object kind) ? BossBlocks.Find(kind as string, type) : null;
            type = block?.Type ?? throw new FormatException($"Unknown building block „{kind}“. This may need a newer version of the game.");
        }
        object result = type.IsValueType || usual == null ? Activator.CreateInstance(type) : usual;
        ReadFields(result, entries);
        return result;
    }

    // Several names at once stand for a combination, e.g. "AttackEffects, Health".
    private static object ToEnum(string names, Type type)
    {
        bool isKnown = !string.IsNullOrEmpty(names) && names.Split(',').All(name => Enum.IsDefined(type, name.Trim()));
        return isKnown ? Enum.Parse(type, names) : null;
    }

    private static FormatException Wrong(object json, Type type) => new FormatException($"„{json}“ is no {type.Name}.");
}
