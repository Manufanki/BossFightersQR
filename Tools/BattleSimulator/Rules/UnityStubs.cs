using System;

// The few parts of Unity the rules mention.
namespace UnityEngine
{
    public class ScriptableObject
    {
        public string name;
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }
    public class Texture2D { }

    [AttributeUsage(AttributeTargets.All)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public sealed class SerializeReference : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public sealed class TextAreaAttribute : Attribute
    {
        public TextAreaAttribute() { }
        public TextAreaAttribute(int min, int max) { }
    }
    [AttributeUsage(AttributeTargets.All)] public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.All)] public sealed class MinAttribute : Attribute { public MinAttribute(float min) { } }
    [AttributeUsage(AttributeTargets.All)] public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute
    {
        public string fileName { get; set; }
        public string menuName { get; set; }
    }

    public static class Mathf
    {
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
    }

    // A mistake in the data must not go unnoticed in thousands of fights.
    public static class Debug
    {
        public static void LogWarning(string message) => throw new InvalidOperationException(message);
        public static void LogError(string message) => throw new InvalidOperationException(message);
    }
}

namespace UnityEngine
{
    public static class JsonUtility
    {
        private static readonly System.Text.Json.JsonSerializerOptions Options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        public static string ToJson(object value) => System.Text.Json.JsonSerializer.Serialize(value, value.GetType(), Options);

        // Unity reports broken text as an ArgumentException, too.
        public static T FromJson<T>(string text)
        {
            try { return System.Text.Json.JsonSerializer.Deserialize<T>(text, Options); }
            catch (System.Text.Json.JsonException exception) { throw new ArgumentException(exception.Message); }
        }
    }
}
