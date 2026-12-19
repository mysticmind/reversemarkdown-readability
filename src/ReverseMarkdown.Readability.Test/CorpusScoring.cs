using System.Text.Json;
using System.Text.RegularExpressions;

namespace ReverseMarkdown.Readability.Test;

// How output is scored against Defuddle's expected Markdown. Shared by DefuddleCorpusTests and the
// comparison tool (tools/ReverseMarkdown.Readability.Compare), so both use the same measure.
public static class CorpusScoring
{
    public sealed record Fixture(string Name, string Html, Uri? Url, Dictionary<string, string> Meta, string ExpectedMarkdown);

    public static IEnumerable<Fixture> Load(string corpusDirectory)
    {
        foreach (var path in Directory.GetFiles(Path.Combine(corpusDirectory, "fixtures"), "*.html").OrderBy(p => p, StringComparer.Ordinal))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            yield return Read(corpusDirectory, name);
        }
    }

    public static Fixture Read(string corpusDirectory, string name)
    {
        var html = File.ReadAllText(Path.Combine(corpusDirectory, "fixtures", name + ".html"));
        var (meta, expected) = SplitExpected(File.ReadAllText(Path.Combine(corpusDirectory, "expected", name + ".md")));
        var url = Regex.Match(html, "^\\s*<!--\\s*\\{\\s*\"url\"\\s*:\\s*\"([^\"]+)\"");
        var baseUrl = url.Success && Uri.TryCreate(url.Groups[1].Value, UriKind.Absolute, out var parsed) ? parsed : null;
        return new Fixture(name, html, baseUrl, meta, expected);
    }

    // Word-overlap precision, recall and F1 of the visible text.
    public static (double Precision, double Recall, double F1) Content(string markdown, string expectedMarkdown)
    {
        var ours = Words(markdown);
        var theirs = Words(expectedMarkdown);
        var overlap = ours.Sum(kv => theirs.TryGetValue(kv.Key, out var c) ? Math.Min(c, kv.Value) : 0);
        int oursTotal = ours.Values.Sum(), theirsTotal = theirs.Values.Sum();
        var precision = oursTotal == 0 ? (theirsTotal == 0 ? 1 : 0) : (double)overlap / oursTotal;
        var recall = theirsTotal == 0 ? 1 : (double)overlap / theirsTotal;
        var f1 = precision + recall == 0 ? 0 : 2 * precision * recall / (precision + recall);
        return (Math.Round(precision, 3), Math.Round(recall, 3), Math.Floor(f1 * 1000) / 1000);
    }

    // For each of title, author and published that Defuddle's output names, whether ours matches.
    public static Dictionary<string, bool> Metadata(Fixture fixture, string? title, string? author, string? published)
    {
        var metadata = new Dictionary<string, bool>();
        void Compare(string field, string? value, Func<string, string> normalize)
        {
            if (fixture.Meta.TryGetValue(field, out var expected) && !string.IsNullOrWhiteSpace(expected))
            {
                metadata[field] = normalize(expected) == normalize(value ?? "");
            }
        }

        Compare("title", title, Normalize);
        Compare("author", author, Normalize);
        Compare("published", published, DateOnly);
        return metadata;
    }

    public static (Dictionary<string, string> Meta, string Markdown) SplitExpected(string text)
    {
        var meta = new Dictionary<string, string>();
        var match = Regex.Match(text, "^```json\\s*\\n(.*?)\\n```\\s*\\n?", RegexOptions.Singleline);
        if (!match.Success)
        {
            return (meta, text);
        }

        using var document = JsonDocument.Parse(match.Groups[1].Value);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                meta[property.Name] = property.Value.GetString()!;
            }
        }

        return (meta, text[match.Length..]);
    }

    // The words of the visible text: link and image targets, HTML tags, bare URLs and Markdown
    // punctuation are dropped, so formatting differences between converters do not count.
    public static Dictionary<string, int> Words(string markdown)
    {
        markdown = Regex.Replace(markdown, @"\]\([^)]*\)", "] ");
        markdown = Regex.Replace(markdown, @"<[^>]+>", " ");
        markdown = Regex.Replace(markdown, @"https?://\S+", " ");
        var counts = new Dictionary<string, int>();
        foreach (Match word in Regex.Matches(markdown.ToLowerInvariant(), @"[\p{L}\p{N}]+"))
        {
            counts[word.Value] = counts.TryGetValue(word.Value, out var c) ? c + 1 : 1;
        }

        return counts;
    }

    public static string Normalize(string value) => Regex.Replace(value.Trim().ToLowerInvariant(), @"\s+", " ");

    public static string DateOnly(string value) =>
        DateTimeOffset.TryParse(value, out var date) ? date.ToString("yyyy-MM-dd") : Normalize(value);

}
