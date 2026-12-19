namespace ReverseMarkdown.Readability.Test;

public class SiteAdapterTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub });
    private static readonly Uri IssueUrl = new("https://tracker.example.com/acme/widgets/issues/7");

    // An issue thread: short comments that generic scoring would treat as clutter.
    private const string Issue = """
        <html><head><title>Crash on save · Issue #7</title><meta name="author" content="Site Bot"></head><body>
        <nav><a href="/">Home</a></nav>
        <div class="thread">
          <div class="comment" data-author="ana" data-time="2026-11-02T10:00:00Z"><div class="body"><p>Saving crashes. <img src="/shots/1.png" alt="Trace"></p></div></div>
          <div class="comment" data-author="ben"><div class="body"><p>Same here.</p><script>track()</script></div></div>
        </div>
        <aside class="sidebar">Labels: bug</aside>
        </body></html>
        """;

    // Builds a new content element from the thread's comments.
    private sealed class TrackerAdapter : SiteAdapter
    {
        public override string Name => "tracker";

        public override SiteContent? Extract(SiteAdapterContext context)
        {
            if (context.Url?.Host != "tracker.example.com")
            {
                return null;
            }

            var document = context.Document;
            var content = document.CreateElement("div");
            foreach (var comment in document.QuerySelectorAll(".comment"))
            {
                var heading = document.CreateElement("h3");
                heading.TextContent = comment.GetAttribute("data-author")!;
                content.AppendChild(heading);
                content.AppendChild(comment.QuerySelector(".body")!);
            }

            var first = document.QuerySelector(".comment")!;
            return new SiteContent(content)
            {
                Title = "Crash on save",
                Author = first.GetAttribute("data-author"),
                Published = first.GetAttribute("data-time"),
            };
        }
    }

    private sealed class NeverAdapter : SiteAdapter
    {
        public int Calls;
        public override string Name => "never";

        public override SiteContent? Extract(SiteAdapterContext context)
        {
            Calls++;
            return null;
        }
    }

    private static ExtractOptions Options(params SiteAdapter[] adapters)
    {
        var options = new ExtractOptions { BaseUrl = IssueUrl };
        foreach (var adapter in adapters)
        {
            options.SiteAdapters.Add(adapter);
        }

        return options;
    }

    [Fact]
    public void Adapter_supplies_the_content_and_metadata()
    {
        var result = Converter.ExtractMainContent(Issue, Options(new TrackerAdapter()));

        Assert.Equal(ExtractionSource.SiteAdapter, result.Source);
        Assert.Equal("tracker", result.SiteAdapter);
        Assert.Equal(
            "### ana\n\nSaving crashes. ![Trace](https://tracker.example.com/shots/1.png)\n\n### ben\n\nSame here.",
            result.Markdown.Replace("\r\n", "\n").Trim());
        Assert.Equal("Crash on save", result.Title);
        Assert.Equal("ana", result.Author);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.Zero), result.PublishedDate);
        Assert.DoesNotContain("track()", result.Html);
        Assert.Single(result.Assets);
    }

    [Fact]
    public void Adapters_are_tried_in_order_and_null_falls_through()
    {
        var never = new NeverAdapter();

        var result = Converter.ExtractMainContent(Issue, Options(never, new TrackerAdapter()));

        Assert.Equal(1, never.Calls);
        Assert.Equal("tracker", result.SiteAdapter);
    }

    [Fact]
    public void Pages_no_adapter_handles_use_scoring()
    {
        var options = Options(new TrackerAdapter());
        options.BaseUrl = new Uri("https://other.example.com/page");

        var result = Converter.ExtractMainContent(Issue, options);

        Assert.NotEqual(ExtractionSource.SiteAdapter, result.Source);
        Assert.Null(result.SiteAdapter);
        Assert.Equal("Site Bot", result.Author);
    }

    [Fact]
    public void ContentSelector_skips_adapters()
    {
        var never = new NeverAdapter();
        var options = Options(never);
        options.ContentSelector = ".thread";

        var result = Converter.ExtractMainContent(Issue, options);

        Assert.Equal(0, never.Calls);
        Assert.Equal(ExtractionSource.ContentSelector, result.Source);
    }

    [Fact]
    public void Other_options_still_apply_to_adapter_content()
    {
        var options = Options(new TrackerAdapter());
        options.HeadingOffset = -1;
        options.FrontMatter = true;
        options.FrontMatterFields = [FrontMatterField.Title, FrontMatterField.Author];
        options.Diagnostics = true;

        var result = Converter.ExtractMainContent(Issue, options);

        Assert.StartsWith("---\ntitle: \"Crash on save\"\nauthor: \"ana\"\n---\n\n## ana", result.Markdown.Replace("\r\n", "\n"));
        Assert.Equal("site adapter tracker", Assert.Single(result.Diagnostics!.Attempts).Description);
    }
}
