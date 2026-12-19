using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ReverseMarkdown.Readability.Test;

// Ratchet tests over Defuddle's fixture corpus (see DefuddleCorpus/README.md). Each fixture's
// content score and metadata matches are compared with baseline.json, and any drop fails the test.
// Set REVERSEMARKDOWN_UPDATE_BASELINE=1 to rewrite the baseline from the current results.
public class DefuddleCorpusTests
{
    private const double Tolerance = 0.001;
    private static readonly string CorpusDirectory = Corpus();
    private static readonly string BaselinePath = Path.Combine(CorpusDirectory, "baseline.json");
    private static readonly bool Update = Environment.GetEnvironmentVariable("REVERSEMARKDOWN_UPDATE_BASELINE") == "1";
    private static readonly Lazy<JsonObject> Baseline = new(() =>
        File.Exists(BaselinePath) ? JsonNode.Parse(File.ReadAllText(BaselinePath))!.AsObject() : new JsonObject());
    private static readonly Dictionary<string, Score> Results = new();
    private static readonly object Gate = new();

    public static IEnumerable<object[]> Fixtures() =>
        Directory.GetFiles(Path.Combine(CorpusDirectory, "fixtures"), "*.html")
            .Select(p => Path.GetFileNameWithoutExtension(p))
            .OrderBy(n => n, StringComparer.Ordinal)
            .Select(n => new object[] { n });

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void DefuddleCorpus(string name)
    {
        var score = Run(name);

        if (Update)
        {
            lock (Gate)
            {
                Results[name] = score;
                WriteBaseline();
            }

            return;
        }

        var baseline = Baseline.Value[name];
        Assert.True(baseline is not null,
            $"{name} has no baseline. Run with REVERSEMARKDOWN_UPDATE_BASELINE=1 and review baseline.json.");

        var expectedF1 = baseline!["f1"]!.GetValue<double>();
        Assert.True(score.F1 >= expectedF1 - Tolerance,
            $"{name}: content F1 dropped from {expectedF1:F3} to {score.F1:F3} (precision {score.Precision:F3}, recall {score.Recall:F3}).");

        foreach (var (field, matches) in score.Metadata)
        {
            if (baseline[field]?.GetValue<bool>() == true)
            {
                Assert.True(matches, $"{name}: {field} used to match Defuddle's and no longer does.");
            }
        }
    }

    private sealed record Score(double Precision, double Recall, double F1, Dictionary<string, bool> Metadata);

    private static Score Run(string name)
    {
        var fixture = CorpusScoring.Read(CorpusDirectory, name);
        var result = new Converter(new Config { Flavor = Config.MarkdownFlavor.GitHub })
            .ExtractMainContent(fixture.Html, new ExtractOptions { BaseUrl = fixture.Url });

        var (precision, recall, f1) = CorpusScoring.Content(result.Markdown, fixture.ExpectedMarkdown);
        return new Score(precision, recall, f1, CorpusScoring.Metadata(fixture, result.Title, result.Author, result.Published));
    }

    private static void WriteBaseline()
    {
        var root = new JsonObject();
        foreach (var (name, score) in Results.OrderBy(r => r.Key, StringComparer.Ordinal))
        {
            var entry = new JsonObject { ["f1"] = score.F1, ["precision"] = score.Precision, ["recall"] = score.Recall };
            foreach (var (field, matches) in score.Metadata.OrderBy(m => m.Key, StringComparer.Ordinal))
            {
                entry[field] = matches;
            }

            root[name] = entry;
        }

        File.WriteAllText(BaselinePath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }

    private static string Corpus([CallerFilePath] string sourceFile = "") =>
        Path.Combine(Path.GetDirectoryName(sourceFile)!, "DefuddleCorpus");
}
