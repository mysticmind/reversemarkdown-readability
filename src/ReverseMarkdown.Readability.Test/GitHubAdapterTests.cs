namespace ReverseMarkdown.Readability.Test;

public class GitHubAdapterTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub, Formatting = { OutputLineEnding = "\n" } });

    // The classic markup, used by pull requests: every post has a .comment-body.
    private const string Classic = """
        <html><head><title>Fix it · Pull Request #9 · acme/widgets</title></head><body>
        <header><a href="/">GitHub</a> <a href="/pulls">Pull requests</a></header>
        <div class="js-discussion">
          <div class="timeline-comment js-comment">
            <h3><a class="author" href="/ana">ana</a> commented <relative-time datetime="2026-03-01T09:00:00Z">Mar 1</relative-time></h3>
            <div class="comment-body markdown-body"><p>This fixes the <code>save</code> crash.</p><img src="/acme/widgets/assets/shot.png" alt="Screenshot"></div>
          </div>
          <div class="review-comment js-comment">
            <h3><a class="author" href="/ben">ben</a> <relative-time datetime="2026-03-02T23:30:00-02:00">Mar 3</relative-time></h3>
            <div class="comment-body markdown-body"><p>Looks good.</p></div>
          </div>
        </div>
        <footer>© GitHub</footer>
        </body></html>
        """;

    // The React issue viewer.
    private const string React = """
        <html><head><title>Crash on save · Issue #7 · acme/widgets</title></head><body>
        <div data-testid="issue-body"><h2 class="sr-only">Description</h2>
          <a data-testid="issue-body-header-author" href="/ana">ana</a> opened <relative-time datetime="2026-02-01T08:00:00Z">Feb 1</relative-time>
          <div data-testid="issue-body-viewer"><div class="markdown-body"><p>Saving a widget crashes the app.</p></div></div>
        </div>
        <div class="react-issue-comment">
          <h3 class="sr-only">ben commented <relative-time datetime="2026-02-02T10:00:00Z">Feb 2</relative-time></h3>
          <a data-testid="avatar-link" href="/ben">ben</a>
          <div class="markdown-body"><p>Same here on version 2.</p></div>
        </div>
        </body></html>
        """;

    private static MainContent Extract(string html, string url, ExtractOptions? options = null)
    {
        options ??= new ExtractOptions();
        options.BaseUrl = new Uri(url);
        return Converter.ExtractMainContent(html, options);
    }

    [Fact]
    public void Classic_markup_gives_the_description_then_quoted_comments()
    {
        var result = Extract(Classic, "https://github.com/acme/widgets/pull/9");

        Assert.Equal("github", result.SiteAdapter);
        Assert.Equal(
            "This fixes the `save` crash.\n\n![Screenshot](https://github.com/acme/widgets/assets/shot.png)\n\n" +
            "***\n\n## Comments\n\n> **ben** · 2026-03-03\n>\n> Looks good.",
            result.Markdown.Trim().Replace("\n> \n", "\n>\n"));
        Assert.Equal("ana", result.Author);
        Assert.Equal("2026-03-01T09:00:00Z", result.Published);
        Assert.Equal("GitHub", result.SiteName);
    }

    [Fact]
    public void React_issue_viewer_is_read_too()
    {
        var result = Extract(React, "https://github.com/acme/widgets/issues/7");

        Assert.Equal("github", result.SiteAdapter);
        Assert.StartsWith("Saving a widget crashes the app.", result.Markdown);
        Assert.Contains("> **ben** · 2026-02-02", result.Markdown);
        Assert.Contains("> Same here on version 2.", result.Markdown);
        Assert.DoesNotContain("Description", result.Markdown);
        Assert.Equal("ana", result.Author);
    }

    [Theory]
    [InlineData("https://github.com/acme/widgets")]
    [InlineData("https://github.com/acme/widgets/blob/main/README.md")]
    [InlineData("https://gitlab.com/acme/widgets/issues/7")]
    public void Other_pages_are_left_to_scoring(string url) =>
        Assert.Null(Extract(Classic, url).SiteAdapter);

    [Fact]
    public void Built_in_adapters_can_be_switched_off()
    {
        var result = Extract(Classic, "https://github.com/acme/widgets/pull/9", new ExtractOptions { BuiltInSiteAdapters = false });

        Assert.Null(result.SiteAdapter);
    }

    [Fact]
    public void The_callers_adapters_come_first()
    {
        var options = new ExtractOptions();
        options.SiteAdapters.Add(new Mine());

        Assert.Equal("mine", Extract(Classic, "https://github.com/acme/widgets/pull/9", options).SiteAdapter);
    }

    private sealed class Mine : SiteAdapter
    {
        public override string Name => "mine";

        public override SiteContent? Extract(SiteAdapterContext context) =>
            new(context.Document.Body!);
    }
}
