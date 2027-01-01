using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

// Everything the players can read, and how it gets into a translation file. Works without the
// Unity Editor, so Tools/BattleSimulator can use it too.
public sealed class TextCollector
{
    public const string English = "Assets/Resources/Texts/en.po";

    private static readonly string[] TextAttributes = { "text", "label", "tooltip", "placeholder-text" };

    // From here on, two German texts count as an old and a new version of the same one.
    private const float SimilarEnough = 0.7f;

    private readonly string _project;
    private readonly PoFile _found = new PoFile();

    public PoFile Found => _found;

    public TextCollector(string project) => _project = project;

    public void AddCode()
    {
        foreach (string path in Files("Assets/Scripts", "*.cs"))
            foreach (PoEntry entry in SourceTexts.Find(File.ReadAllText(path)))
                Add(entry, Shorten(path));
        foreach ((string context, string text) in BossWords.Sources)
            Add(context, text, "BossWords");
        foreach ((string context, string text) in BossBlocks.All.Concat(CardBlocks.All).SelectMany(block => block.Sources))
            Add(context, text, "BossBlocks");
    }

    public void AddScreens()
    {
        foreach (string path in Files("Assets/UI", "*.uxml"))
            foreach (XAttribute attribute in XDocument.Load(path).Descendants().Attributes().Where(attribute => TextAttributes.Contains(attribute.Name.LocalName)))
                Add(null, attribute.Value, Shorten(path));
    }

    public void AddCards(IEnumerable<CardData> cards)
    {
        foreach (CardData card in cards)
        {
            Add(null, card.cardName, $"Karte: {card.name}");
            Add(null, card.description, $"Karte: {card.name}");
            foreach (SpecialCardEffect effect in card.effects.OfType<SpecialCardEffect>())
                Add(null, effect.description, $"Karte: {card.name}");
        }
    }

    public void AddHeroCards(IEnumerable<HeroCardData> cards)
    {
        foreach (HeroCardData card in cards)
            Add(null, card.cardName, $"Heldenkarte: {card.name}");
    }

    public void AddCurses(IEnumerable<CurseCardData> curses)
    {
        foreach (CurseCardData curse in curses)
        {
            Add(null, curse.cardName, $"Fluch: {curse.name}");
            Add(null, curse.description, $"Fluch: {curse.name}");
        }
    }

    public void AddCampaigns(IEnumerable<CampaignData> campaigns)
    {
        foreach (CampaignData campaign in campaigns)
            Add(null, campaign.title, $"Kampagne: {campaign.name}");
    }

    public void AddBosses(IEnumerable<BossData> bosses)
    {
        foreach (BossData boss in bosses)
            foreach (string text in BossTexts.GetAll(boss))
                Add(null, text, $"Boss: {boss.name}");
    }

    private IEnumerable<string> Files(string folder, string pattern) =>
        Directory.GetFiles(Path.Combine(_project, folder), pattern, SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal);

    private static string Shorten(string path) => Path.GetFileName(path);

    private void Add(string context, string text, string place) => Add(new PoEntry { Context = context, Text = text }, place);

    private void Add(PoEntry entry, string place)
    {
        // Values alone can need a translation too: "{0}-{1}" is "{0} {1}" in English.
        if (string.IsNullOrEmpty(entry.Text) || !entry.Text.Any(letter => char.IsLetter(letter) || letter == '{'))
            return;
        if (_found.FindEntry(entry.Key) is PoEntry known)
            entry = known;
        else
            _found.Add(entry);
        if (!entry.Places.Contains(place))
            entry.Places.Add(place);
    }

    // The new translation file: all texts of the game with the translations that are already there.
    public PoFile Update(PoFile old)
    {
        var updated = new PoFile(old.Header);
        List<PoEntry> unused = old.Entries.Where(entry => _found.FindEntry(entry.Key) == null && entry.Translations[0].Length > 0).ToList();
        foreach (PoEntry entry in _found.Entries)
        {
            if (old.FindEntry(entry.Key) is PoEntry known && known.Plural == null == (entry.Plural == null))
                Take(entry, known);
            else if (unused.Where(other => other.Plural == null == (entry.Plural == null)).Select(other => (Entry: other, Likeness: GetLikeness(other.Text, entry.Text)))
                .OrderByDescending(pair => pair.Likeness).FirstOrDefault() is var best && best.Likeness >= SimilarEnough)
            {
                Take(entry, best.Entry);
                entry.NeedsReview = true;
                unused.Remove(best.Entry);
            }
            updated.Add(entry);
        }
        return updated;
    }

    private static void Take(PoEntry entry, PoEntry from)
    {
        entry.Translations = from.Translations;
        entry.NeedsReview = from.NeedsReview;
        entry.Notes.AddRange(from.Notes);
    }

    // 1 for equal texts, 0 for texts without anything in common.
    private static float GetLikeness(string one, string other)
    {
        int longest = Math.Max(one.Length, other.Length);
        if (longest == 0 || Math.Abs(one.Length - other.Length) > longest * (1 - SimilarEnough))
            return 0;
        var row = Enumerable.Range(0, other.Length + 1).ToArray();
        for (int i = 1; i <= one.Length; i++)
        {
            int diagonal = row[0];
            row[0] = i;
            for (int j = 1; j <= other.Length; j++)
            {
                int cost = Math.Min(Math.Min(row[j], row[j - 1]) + 1, diagonal + (one[i - 1] == other[j - 1] ? 0 : 1));
                diagonal = row[j];
                row[j] = cost;
            }
        }
        return 1 - (float)row[other.Length] / longest;
    }

    // What is wrong with a translation: missing texts and lost or unknown values.
    public List<string> FindProblems(PoFile translation)
    {
        var problems = new List<string>();
        foreach (PoEntry entry in _found.Entries)
        {
            PoEntry translated = translation.FindEntry(entry.Key);
            if (translated == null)
                problems.Add($"Fehlt in der Datei: {entry.Text} ({string.Join(", ", entry.Places)})");
            else if (!translated.IsDone)
                problems.Add($"Noch nicht übersetzt: {entry.Text} ({string.Join(", ", entry.Places)})");
            else
                foreach (string text in translated.Translations)
                    if (GetValues(text) != GetValues(entry.Text))
                        problems.Add($"Andere Werte in Klammern: {entry.Text} / {text}");
        }
        return problems;
    }

    // {0}, {damage}, [ ... ]: everything the game fills in or leaves out. {number} is English for {zahl}.
    private static string GetValues(string text) => string.Join(" ", System.Text.RegularExpressions.Regex.Matches(text, @"\{[^{}]*\}")
        .Cast<System.Text.RegularExpressions.Match>().Select(match => match.Value.Replace("{number}", "{zahl}")).Distinct().OrderBy(value => value, StringComparer.Ordinal));
}
