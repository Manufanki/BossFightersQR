using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Text to values and back. Objects are dictionaries, lists are lists, numbers are doubles. Unity's
// own JsonUtility cannot read entries of different kinds in one list.
public static class Json
{
    // Nobody builds anything this deep, but a broken or malicious file might be.
    private const int MostLevels = 64;

    public static string Write(object value)
    {
        var text = new StringBuilder();
        Write(text, value);
        return text.ToString();
    }

    private static void Write(StringBuilder text, object value)
    {
        switch (value)
        {
            case null: text.Append("null"); break;
            case string words: WriteString(text, words); break;
            case bool truth: text.Append(truth ? "true" : "false"); break;
            case int number: text.Append(number.ToString(CultureInfo.InvariantCulture)); break;
            case float number: text.Append(((double)(decimal)number).ToString("R", CultureInfo.InvariantCulture)); break;
            case double number: text.Append(number.ToString("R", CultureInfo.InvariantCulture)); break;
            case IDictionary<string, object> entries:
                text.Append('{');
                bool isFirst = true;
                foreach (KeyValuePair<string, object> entry in entries)
                {
                    if (!isFirst)
                        text.Append(',');
                    isFirst = false;
                    WriteString(text, entry.Key);
                    text.Append(':');
                    Write(text, entry.Value);
                }
                text.Append('}');
                break;
            case IEnumerable<object> items:
                text.Append('[');
                int count = 0;
                foreach (object item in items)
                {
                    if (count++ > 0)
                        text.Append(',');
                    Write(text, item);
                }
                text.Append(']');
                break;
            default: throw new ArgumentException($"{value.GetType()} has no place in JSON.");
        }
    }

    private static void WriteString(StringBuilder text, string words)
    {
        text.Append('"');
        foreach (char letter in words)
        {
            switch (letter)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                default:
                    if (letter < ' ')
                        text.Append("\\u").Append(((int)letter).ToString("x4"));
                    else
                        text.Append(letter);
                    break;
            }
        }
        text.Append('"');
    }

    // Throws a FormatException for anything that is not JSON.
    public static object Read(string text)
    {
        var reader = new Reader(text ?? string.Empty);
        object value = reader.ReadValue(0);
        reader.ExpectEnd();
        return value;
    }

    private sealed class Reader
    {
        private readonly string _text;
        private int _at;

        public Reader(string text) => _text = text;

        public void ExpectEnd()
        {
            SkipSpace();
            if (_at < _text.Length)
                throw Error();
        }

        public object ReadValue(int level)
        {
            if (level > MostLevels)
                throw Error();
            SkipSpace();
            switch (Peek())
            {
                case '{': return ReadObject(level);
                case '[': return ReadList(level);
                case '"': return ReadString();
                case 't': return ReadWord("true", true);
                case 'f': return ReadWord("false", false);
                case 'n': return ReadWord("null", null);
                default: return ReadNumber();
            }
        }

        private Dictionary<string, object> ReadObject(int level)
        {
            var entries = new Dictionary<string, object>();
            _at++;
            if (Skip('}'))
                return entries;
            do
            {
                SkipSpace();
                string key = ReadString();
                if (!Skip(':'))
                    throw Error();
                entries[key] = ReadValue(level + 1);
            }
            while (Skip(','));
            if (!Skip('}'))
                throw Error();
            return entries;
        }

        private List<object> ReadList(int level)
        {
            var items = new List<object>();
            _at++;
            if (Skip(']'))
                return items;
            do
                items.Add(ReadValue(level + 1));
            while (Skip(','));
            if (!Skip(']'))
                throw Error();
            return items;
        }

        private string ReadString()
        {
            if (Peek() != '"')
                throw Error();
            _at++;
            var words = new StringBuilder();
            while (true)
            {
                char letter = Next();
                if (letter == '"')
                    return words.ToString();
                if (letter != '\\')
                {
                    words.Append(letter);
                    continue;
                }
                letter = Next();
                switch (letter)
                {
                    case 'n': words.Append('\n'); break;
                    case 'r': words.Append('\r'); break;
                    case 't': words.Append('\t'); break;
                    case 'b': words.Append('\b'); break;
                    case 'f': words.Append('\f'); break;
                    case 'u':
                        if (_at + 4 > _text.Length || !int.TryParse(_text.Substring(_at, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int code))
                            throw Error();
                        words.Append((char)code);
                        _at += 4;
                        break;
                    case '"': case '\\': case '/': words.Append(letter); break;
                    default: throw Error();
                }
            }
        }

        private object ReadNumber()
        {
            int start = _at;
            while (_at < _text.Length && "+-.eE0123456789".IndexOf(_text[_at]) >= 0)
                _at++;
            if (!double.TryParse(_text.Substring(start, _at - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                || double.IsInfinity(number))
                throw Error();
            return number;
        }

        private object ReadWord(string word, object value)
        {
            if (string.CompareOrdinal(_text, _at, word, 0, word.Length) != 0)
                throw Error();
            _at += word.Length;
            return value;
        }

        private bool Skip(char letter)
        {
            SkipSpace();
            if (Peek() != letter)
                return false;
            _at++;
            return true;
        }

        private void SkipSpace()
        {
            while (_at < _text.Length && char.IsWhiteSpace(_text[_at]))
                _at++;
        }

        private char Peek() => _at < _text.Length ? _text[_at] : '\0';
        private char Next() => _at < _text.Length ? _text[_at++] : throw Error();
        private FormatException Error() => new FormatException($"No valid JSON at position {_at}.");
    }
}
