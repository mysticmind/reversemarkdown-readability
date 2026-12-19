// Compares ReverseMarkdown.Readability with SmartReader on Defuddle's fixture corpus, scored the
// same way as the corpus tests: word-overlap F1 of the visible text against Defuddle's expected
// Markdown, plus title, author and published date. SmartReader returns HTML, so its content is
// converted with the same ReverseMarkdown converter. "ReverseMarkdown alone" converts the whole
// page with no extraction, as a floor.
//
//   dotnet run -c Release --project tools/ReverseMarkdown.Readability.Compare [-- --details out.csv]
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ReverseMarkdown;
using ReverseMarkdown.Readability;
using ReverseMarkdown.Readability.Test;

var root = FindRepoRoot();
var corpus = Path.Combine(root, "src", "ReverseMarkdown.Readability.Test", "DefuddleCorpus");
var fixtures = CorpusScoring.Load(corpus).ToList();
var converter = new Converter(new Config { Flavor = Config.MarkdownFlavor.GitHub });

var contenders = new (string Name, Func<CorpusScoring.Fixture, Output> Run)[]
{
    ("ReverseMarkdown.Readability", f =>
    {
        var r = converter.ExtractMainContent(f.Html, new ExtractOptions { BaseUrl = f.Url });
        return new Output(r.Markdown, r.Title, r.Author, r.Published);
    }),
    ("SmartReader + ReverseMarkdown", f =>
    {
        // The (uri, text) constructor works on the HTML given; ParseArticle(uri, userAgent) would fetch.
        var article = new SmartReader.Reader((f.Url ?? new Uri("https://example.com/")).AbsoluteUri, f.Html).GetArticle();
        var markdown = string.IsNullOrEmpty(article.Content) ? "" : ToMarkdown(article.Content);
        var author = string.IsNullOrWhiteSpace(article.Author) ? article.Byline : article.Author;
        return new Output(markdown, article.Title, author,
            article.PublicationDate?.ToString("o", CultureInfo.InvariantCulture));
    }),
    ("ReverseMarkdown alone (no extraction)", f => new Output(ToMarkdown(f.Html), null, null, null)),
};

// Parse and Render, as the extractor does. Convert passes HTML containing a comment through
// unchanged in the CommonMark-based flavors, and every fixture starts with one.
string ToMarkdown(string html) => converter.Render(converter.Parse(html, new ParseOptions { MarkdownInline = true }));

var scores = contenders.ToDictionary(c => c.Name, _ => new List<Row>());
foreach (var (name, run) in contenders)
{
    foreach (var fixture in fixtures)
    {
        Output output;
        try
        {
            output = run(fixture);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"{name} threw on {fixture.Name}: {e.GetType().Name}: {e.Message}");
            output = new Output("", null, null, null);
        }

        var (_, _, f1) = CorpusScoring.Content(output.Markdown, fixture.ExpectedMarkdown);
        scores[name].Add(new Row(fixture.Name, f1, CorpusScoring.Metadata(fixture, output.Title, output.Author, output.Published)));
    }
}

var timings = contenders.ToDictionary(c => c.Name, c => TimePerPage(c.Run, fixtures));

var report = new StringBuilder();
report.AppendLine($"Defuddle corpus: {fixtures.Count} fixtures. Content F1 is word overlap with Defuddle's expected output.");
report.AppendLine();
report.AppendLine("| Extractor | Mean F1 | Median F1 | F1 >= 0.9 | Title | Author | Published | ms per page |");
report.AppendLine("|---|---|---|---|---|---|---|---|");
foreach (var (name, _) in contenders)
{
    var rows = scores[name];
    var f1s = rows.Select(r => r.F1).OrderBy(x => x).ToList();
    report.Append($"| {name} | {f1s.Average():F3} | {Median(f1s):F3} | {f1s.Count(x => x >= 0.9)} | ");
    foreach (var field in new[] { "title", "author", "published" })
    {
        var judged = rows.Where(r => r.Metadata.ContainsKey(field)).ToList();
        var matched = judged.Count(r => r.Metadata[field]);
        report.Append(name.StartsWith("ReverseMarkdown alone") ? "| " : $"{matched}/{judged.Count} | ");
    }

    report.AppendLine($"{timings[name]:F2} |");
}

var ours = scores[contenders[0].Name];
var theirs = scores[contenders[1].Name];
var better = ours.Zip(theirs).Count(p => p.First.F1 > p.Second.F1 + 0.01);
var worse = ours.Zip(theirs).Count(p => p.First.F1 < p.Second.F1 - 0.01);
report.AppendLine();
report.AppendLine($"Head to head (F1 difference over 0.01): ReverseMarkdown.Readability better on {better}, " +
                  $"SmartReader better on {worse}, tied on {fixtures.Count - better - worse}.");

// The tool may resolve a different AngleSharp than the library's tests; check our scores still match.
var baseline = JsonDocument.Parse(File.ReadAllText(Path.Combine(corpus, "baseline.json"))).RootElement;
var drift = ours.Where(r => baseline.TryGetProperty(r.Name, out var b) && Math.Abs(b.GetProperty("f1").GetDouble() - r.F1) > 0.0005).ToList();
report.AppendLine(drift.Count == 0
    ? "ReverseMarkdown.Readability scores here match the corpus test baseline."
    : $"Warning: {drift.Count} fixtures score differently from the corpus test baseline (a dependency version differs): {string.Join(", ", drift.Take(10).Select(d => d.Name))}");
report.AppendLine($"Timing: median of 5 runs over the whole corpus after a warm-up, on {Environment.ProcessorCount} logical cores, .NET {Environment.Version}, single thread.");

Console.WriteLine(report);

var detailsIndex = Array.IndexOf(args, "--details");
if (detailsIndex >= 0 && detailsIndex + 1 < args.Length)
{
    var csv = new StringBuilder("fixture,readability_f1,smartreader_f1,difference\n");
    foreach (var (o, t) in ours.Zip(theirs).OrderBy(p => p.First.F1 - p.Second.F1))
    {
        csv.AppendLine(FormattableString.Invariant($"{o.Name},{o.F1},{t.F1},{o.F1 - t.F1:F3}"));
    }

    File.WriteAllText(args[detailsIndex + 1], csv.ToString());
    Console.WriteLine($"Per-fixture scores written to {Path.GetFullPath(args[detailsIndex + 1])}");
}

static double TimePerPage(Func<CorpusScoring.Fixture, Output> run, List<CorpusScoring.Fixture> fixtures)
{
    void Pass()
    {
        foreach (var fixture in fixtures)
        {
            try { run(fixture); } catch { /* scored above */ }
        }
    }

    Pass();
    var runs = new List<double>();
    for (var i = 0; i < 5; i++)
    {
        var watch = Stopwatch.StartNew();
        Pass();
        runs.Add(watch.Elapsed.TotalMilliseconds / fixtures.Count);
    }

    return Median(runs.OrderBy(x => x).ToList());
}

static double Median(List<double> sorted) =>
    sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "src", "ReverseMarkdown.Readability.Test", "DefuddleCorpus")))
        {
            return dir.FullName;
        }
    }

    throw new InvalidOperationException("Run from inside the repository.");
}

internal sealed record Output(string Markdown, string? Title, string? Author, string? Published);

internal sealed record Row(string Name, double F1, Dictionary<string, bool> Metadata);
