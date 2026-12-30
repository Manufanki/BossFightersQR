using System;

// The few parts of Unity the rules mention.
namespace UnityEngine
{
    public class ScriptableObject { public string name; }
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
