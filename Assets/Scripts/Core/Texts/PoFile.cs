using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// One text and its translation.
public sealed class PoEntry
{
    public string Context;
    public string Text;

    // Only for texts that depend on a count.
    public string Plural;

    // One translation, or one for 1 and one for every other count.
    public string[] Translations = { string.Empty };

    // Where the text is used ("#:" in the file).
    public readonly List<string> Places = new List<string>();

    // Notes of translators ("#" in the file).
    public readonly List<string> Notes = new List<string>();

    // The German text has changed since ("#, fuzzy" in the file). Not used until someone has looked at it.
    public bool NeedsReview;

    public bool IsDone => !NeedsReview && Translations.All(text => text.Length > 0);
    public string Key => GetKey(Context, Text);
    public static string GetKey(string context, string text) => context == null ? text : context + "\u0004" + text;
}

// A translation in the gettext format, which tools such as Poedit can edit.
public sealed class PoFile
{
    private readonly Dictionary<string, PoEntry> _byKey = new Dictionary<string, PoEntry>();
    private readonly List<PoEntry> _entries = new List<PoEntry>();

    public IReadOnlyList<PoEntry> Entries => _entries;
    public string Header { get; private set; } = string.Empty;

    public PoFile(string header = "") => Header = header;

    public void Add(PoEntry entry)
    {
        if (_byKey.ContainsKey(entry.Key))
            throw new FormatException($"The text \"{entry.Text}\" is there twice.");
        _byKey.Add(entry.Key, entry);
        _entries.Add(entry);
    }

    public PoEntry FindEntry(string key) => _byKey.TryGetValue(key, out PoEntry entry) ? entry : null;

    // Null without a finished translation.
    public string Find(string context, string text) =>
        text != null && _byKey.TryGetValue(PoEntry.GetKey(context, text), out PoEntry entry) && entry.IsDone ? entry.Translations[0] : null;

    public string FindPlural(string text, int count) =>
        _byKey.TryGetValue(text, out PoEntry entry) && entry.IsDone ? entry.Translations[count == 1 ? 0 : entry.Translations.Length - 1] : null;

    public static PoFile Read(string content)
    {
        var file = new PoFile();
        var entry = new PoEntry();
        bool hasText = false;
        // Appends to the field the last keyword has named.
        Action<string> append = null;

        void Finish()
        {
            if (hasText && entry.Text.Length == 0 && entry.Context == null)
                file.Header = entry.Translations[0];
            else if (hasText)
                file.Add(entry);
            entry = new PoEntry();
            hasText = false;
            append = null;
        }

        foreach (string raw in content.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0)
                Finish();
            else if (line[0] == '#')
            {
                // Entries that are no longer used.
                if (line.StartsWith("#~", StringComparison.Ordinal))
                    continue;
                if (hasText)
                    Finish();
                PoEntry current = entry;
                if (line.StartsWith("#:", StringComparison.Ordinal))
                    current.Places.Add(line.Substring(2).Trim());
                else if (line.StartsWith("#,", StringComparison.Ordinal))
                    current.NeedsReview |= line.Contains("fuzzy");
                else if (line.StartsWith("# ", StringComparison.Ordinal))
                    current.Notes.Add(line.Substring(2));
            }
            else
            {
                int quote = line.IndexOf('"');
                if (quote < 0 || line.Length < quote + 2 || line[line.Length - 1] != '"')
                    throw new FormatException($"Cannot read this line: {line}");
                string keyword = line.Substring(0, quote).Trim();
                if (hasText && (keyword == "msgctxt" || keyword == "msgid"))
                    Finish();
                PoEntry current = entry;
                switch (keyword)
                {
                    case "": break;
                    case "msgctxt":
                        current.Context = string.Empty;
                        append = text => current.Context += text;
                        break;
                    case "msgid":
                        current.Text = string.Empty;
                        append = text => current.Text += text;
                        break;
                    case "msgid_plural":
                        current.Plural = string.Empty;
                        append = text => current.Plural += text;
                        break;
                    default:
                        if (!keyword.StartsWith("msgstr", StringComparison.Ordinal) || current.Text == null)
                            throw new FormatException($"Cannot read this line: {line}");
                        hasText = true;
                        int index = keyword.EndsWith("]", StringComparison.Ordinal) ? keyword[keyword.Length - 2] - '0' : 0;
                        if (index >= current.Translations.Length)
                            current.Translations = current.Translations.Append(string.Empty).ToArray();
                        append = text => current.Translations[index] += text;
                        break;
                }
                if (append == null)
                    throw new FormatException($"Cannot read this line: {line}");
                append(Unescape(line.Substring(quote + 1, line.Length - quote - 2)));
            }
        }
        Finish();
        return file;
    }

    public string Write()
    {
        var text = new StringBuilder();
        WriteText(text, "msgid", string.Empty);
        WriteText(text, "msgstr", Header);
        foreach (PoEntry entry in _entries)
        {
            text.Append('\n');
            foreach (string note in entry.Notes)
                text.Append("# ").Append(note).Append('\n');
            foreach (string place in entry.Places)
                text.Append("#: ").Append(place).Append('\n');
            if (entry.NeedsReview)
                text.Append("#, fuzzy\n");
            if (entry.Context != null)
                WriteText(text, "msgctxt", entry.Context);
            WriteText(text, "msgid", entry.Text);
            if (entry.Plural == null)
            {
                WriteText(text, "msgstr", entry.Translations[0]);
                continue;
            }
            WriteText(text, "msgid_plural", entry.Plural);
            for (int i = 0; i < 2; i++)
                WriteText(text, $"msgstr[{i}]", i < entry.Translations.Length ? entry.Translations[i] : string.Empty);
        }
        return text.ToString();
    }

    // Texts with several lines get one line in the file for each of them.
    private static void WriteText(StringBuilder text, string keyword, string value)
    {
        text.Append(keyword).Append(' ');
        string[] lines = value.Split('\n');
        if (lines.Length > 1)
            text.Append("\"\"\n");
        for (int i = 0; i < lines.Length; i++)
        {
            bool isLast = i == lines.Length - 1;
            if (isLast && i > 0 && lines[i].Length == 0)
                break;
            text.Append('"').Append(lines[i].Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\t", "\\t").Replace("\r", string.Empty)).Append(isLast ? "\"\n" : "\\n\"\n");
        }
    }

    private static string Unescape(string text)
    {
        if (text.IndexOf('\\') < 0)
            return text;
        var result = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != '\\' || i == text.Length - 1)
            {
                result.Append(text[i]);
                continue;
            }
            i++;
            result.Append(text[i] == 'n' ? '\n' : text[i] == 't' ? '\t' : text[i]);
        }
        return result.ToString();
    }
}
