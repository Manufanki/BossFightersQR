using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// Finds the texts in C# code: the strings inside Texts.Get, In, Format and Count, and all strings
// of fields marked with [TextSource].
public static class SourceTexts
{
    private static readonly Regex Calls = new Regex(@"(?<![\w.])Texts\.(Get|In|Format|Count)\(");
    private static readonly Regex Marked = new Regex(@"\bTextSource\]");

    public static IEnumerable<PoEntry> Find(string code)
    {
        foreach (Match call in Calls.Matches(code))
        {
            if (IsComment(code, call.Index))
                continue;
            int at = call.Index + call.Length;
            switch (call.Groups[1].Value)
            {
                case "Get":
                    if (code[at] == '"')
                        yield return new PoEntry { Text = ReadString(code, ref at) };
                    break;
                case "In":
                    if (code[at] != '"')
                        break;
                    string context = ReadString(code, ref at);
                    at = SkipTo(code, at, ',') + 2;
                    if (code[at] == '"')
                        yield return new PoEntry { Context = context, Text = ReadString(code, ref at) };
                    break;
                case "Format":
                    at++;
                    yield return new PoEntry { Text = ReadString(code, ref at, true) };
                    break;
                case "Count":
                    at = SkipTo(code, at, ',') + 2;
                    string one = ReadString(code, ref at);
                    at = SkipTo(code, at, ',') + 2;
                    yield return new PoEntry { Text = one, Plural = ReadString(code, ref at), Translations = new[] { string.Empty, string.Empty } };
                    break;
            }
        }

        foreach (Match mark in Marked.Matches(code))
            for (int at = mark.Index; code[at] != ';'; at++)
                if (code[at] == '"')
                {
                    string text = ReadString(code, ref at);
                    at--;
                    if (text.Any(char.IsLetter))
                        yield return new PoEntry { Text = text };
                }
    }

    private static bool IsComment(string code, int at)
    {
        int start = code.LastIndexOf('\n', at) + 1;
        return code.Substring(start, at - start).Contains("//");
    }

    // The position of the next sign outside of brackets and strings.
    private static int SkipTo(string code, int at, params char[] signs)
    {
        for (int depth = 0; ; at++)
        {
            char sign = code[at];
            if (depth == 0 && signs.Contains(sign))
                return at;
            if (sign == '"')
            {
                bool isInterpolated = at > 0 && code[at - 1] == '$';
                ReadString(code, ref at, isInterpolated);
                at--;
            }
            else if (sign == '\'')
                at = code.IndexOf('\'', code[at + 1] == '\\' ? at + 3 : at + 1);
            else if ("([{".IndexOf(sign) >= 0)
                depth++;
            else if (")]}".IndexOf(sign) >= 0)
                depth--;
        }
    }

    // Starts at the opening quote and ends behind the closing one. The values of an interpolated
    // string become {0}, {1} and so on, as in FormattableString.Format.
    private static string ReadString(string code, ref int at, bool isInterpolated = false)
    {
        if (code[at] != '"')
            throw new FormatException($"Expected a string: {code.Substring(at, Math.Min(60, code.Length - at))}");
        var text = new StringBuilder();
        int values = 0;
        for (at++; code[at] != '"'; at++)
        {
            if (code[at] == '\\')
            {
                at++;
                text.Append(code[at] == 'n' ? '\n' : code[at] == 't' ? '\t' : code[at]);
            }
            else if (isInterpolated && code[at] == '{' && code[at + 1] == '{')
            {
                text.Append("{{");
                at++;
            }
            else if (isInterpolated && code[at] == '{')
            {
                int end = SkipTo(code, at + 1, '}', ':', ',');
                int close = code[end] == '}' ? end : SkipTo(code, end + 1, '}');
                text.Append('{').Append(values++).Append(code, end, close - end).Append('}');
                at = close;
            }
            else
                text.Append(code[at]);
        }
        at++;
        return text.ToString();
    }
}
