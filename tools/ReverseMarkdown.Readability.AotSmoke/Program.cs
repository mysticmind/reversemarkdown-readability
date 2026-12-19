// Native AOT smoke test: published with PublishAot=true to prove ReverseMarkdown.Readability
// extracts correctly in a trimmed, ahead-of-time-compiled app, including JSON-LD metadata read
// with System.Text.Json. Exits non-zero if the output is wrong, so CI fails on a regression.
using ReverseMarkdown;
using ReverseMarkdown.Readability;

const string page = """
    <html><head><title>Smoke | Site</title>
    <script type="application/ld+json">{"@type":"Article","headline":"Smoke test article","author":{"name":"AOT"}}</script>
    </head><body><nav><a href="/">Home</a></nav>
    <article><p>This article body has enough words to be chosen as the main content of the page, with commas, too.</p>
    <p>A second paragraph keeps the extractor confident that this is the real content and not navigation.</p></article>
    </body></html>
    """;

var options = new ExtractOptions { Diagnostics = true, FrontMatter = true };
options.FrontMatterExtra["tags"] = new[] { "smoke" };
var article = new Converter().ExtractMainContent(page, options);
Console.WriteLine(article.Markdown);

if (article.Title != "Smoke test article" || article.Author != "AOT" ||
    !article.Markdown.Contains("second paragraph") || article.Markdown.Contains("Home") ||
    article.Diagnostics is null ||
    !article.Markdown.StartsWith("---") || !article.Markdown.Contains("title: \"Smoke test article\"") ||
    !article.Markdown.Contains("  - \"smoke\""))
{
    Console.Error.WriteLine("AOT smoke FAILED: unexpected extraction output.");
    return 1;
}

// The extension points: a stream, both hooks, the asset rewrite and a site adapter.
var extended = new ExtractOptions
{
    BaseUrl = new Uri("https://smoke.example.com/post"),
    HeadingOffset = 1,
    OnDocumentParsed = document => document.QuerySelector("nav")?.Remove(),
    OnBeforeConvert = content => content.AppendChild(content.Owner!.CreateElement("hr")),
    RewriteAssetUrl = asset => "local/" + asset.Kind,
};
extended.SiteAdapters.Add(new SmokeAdapter());

using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
    page.Replace("<article>", "<article><h1>Heading</h1><img src=\"/a.png\" alt=\"A\">")));
var adapted = await new Converter().ExtractMainContentAsync(stream, extended);
Console.WriteLine(adapted.Markdown);

if (adapted.SiteAdapter != "smoke" || adapted.Source != ExtractionSource.SiteAdapter ||
    !adapted.Markdown.Contains("## Heading") || !adapted.Markdown.Contains("![A](local/Image)") ||
    adapted.Assets.Count != 1 || adapted.Assets[0].Url != "https://smoke.example.com/a.png")
{
    Console.Error.WriteLine("AOT smoke FAILED: unexpected output from the extension points.");
    return 1;
}

Console.WriteLine("AOT smoke OK");
return 0;

sealed class SmokeAdapter : SiteAdapter
{
    public override string Name => "smoke";

    public override SiteContent? Extract(SiteAdapterContext context) =>
        context.Document.QuerySelector("article") is { } article ? new SiteContent(article) : null;
}
