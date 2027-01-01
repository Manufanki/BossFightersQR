using System;
using System.Globalization;

public enum Language { German, English }

// Marks fields whose strings are shown to the players but translated only when they are used.
// Everything else that is translated stands directly inside one of the calls below. Both are how
// the menu entry "BossFightersQR > Texte einsammeln" finds the texts for the translations.
[AttributeUsage(AttributeTargets.Field)]
public sealed class TextSourceAttribute : Attribute { }

// The texts of the game in the chosen language. The German text in the code is the key, its
// translation stands in Assets/Resources/Texts/en.po. Without a translation it stays German.
public static class Texts
{
    private static readonly CultureInfo GermanNumbers = new CultureInfo("") { NumberFormat = { NumberDecimalSeparator = "," } };
    private static readonly CultureInfo EnglishNumbers = new CultureInfo("");

    private static PoFile _translation;

    public static Language Language { get; private set; }
    public static CultureInfo Numbers => Language == Language.German ? GermanNumbers : EnglishNumbers;

    // German needs no translation.
    public static void Use(Language language, PoFile translation = null)
    {
        Language = language;
        _translation = language == Language.German ? null : translation;
    }

    public static string Get(string german) => _translation?.Find(null, german) ?? german;

    // For words that need another translation depending on where they stand.
    public static string In(string context, string german) => _translation?.Find(context, german) ?? Get(german);

    // For texts with values: Texts.Format($"{name} verliert {amount} Leben."). In the translation the
    // values are called {0}, {1} and so on, in any order.
    public static string Format(FormattableString german) => string.Format(Numbers, Get(german.Format), german.GetArguments());

    // {0} is the count, further values follow as {1}, {2} and so on.
    public static string Count(int count, string one, string many, params object[] more)
    {
        string text = _translation?.FindPlural(one, count) ?? (count == 1 ? one : many);
        var values = new object[more.Length + 1];
        values[0] = count;
        more.CopyTo(values, 1);
        return string.Format(Numbers, text, values);
    }
}
