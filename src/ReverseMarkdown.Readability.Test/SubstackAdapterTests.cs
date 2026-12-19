namespace ReverseMarkdown.Readability.Test;

public class SubstackAdapterTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub, Formatting = { OutputLineEnding = "\n" } });

    private const string Post = """
        <html><head><title>Weekly notes - by Ana</title>
        <link rel="preconnect" href="https://substackcdn.com">
        <meta name="author" content="Ana"></head><body>
        <div class="post"><h1 class="post-title">Weekly notes</h1><h3 class="subtitle">What changed this week</h3>
        <div class="available-content"><div class="body markup">
          <p>The first paragraph of the post, long enough to read as the opening of an article.</p>
          <p class="button-wrapper" data-component-name="ButtonCreateButton"><a href="?action=share">Share</a></p>
          <div><hr></div>
          <p>Read next</p>
          <div data-component-name="DigestPostEmbed"><a href="https://other.substack.com/p/x"><h4>Another post</h4></a></div>
          <div><hr></div>
          <p>The second paragraph.</p>
          <div data-component-name="SubscribeWidgetToDOM" class="subscription-widget"><form><input type="email"></form></div>
        </div></div></div>
        </body></html>
        """;

    private const string NoteFeed = """
        <html><head><title>Ana (@ana)</title>
        <meta property="og:image" content="https://cdn.example.com/full.jpg"></head><body>
        <div class="card">
          <a href="/@ana"><img src="/avatar.jpg" alt="Ana's avatar"></a><a href="/@ana">Ana</a> <a href="/@ana/note/c-1">2d</a>
          <div class="feedCommentBody-x1"><div class="ProseMirror FeedProseMirror"><p>The note we want.</p></div></div>
          <div class="imageGrid-a1"><img src="/a.jpg" alt="first"><img src="/b.jpg" alt="second"></div>
        </div>
        <div class="card">
          <a href="/@ben">Ben</a>
          <div class="feedCommentBody-x1"><div class="ProseMirror FeedProseMirror"><p>Somebody else's note.</p></div></div>
        </div>
        </body></html>
        """;

    // A note page as the server may send it, before the client renders the note: only the
    // schema.org data holds the text.
    private const string NoteData = """
        <html><head><title>Ana (@ana)</title>
        <script type="application/ld+json">{"@context":"https://schema.org","@type":"SocialMediaPosting",
          "text":"First paragraph.\n\nSecond paragraph.","dateCreated":"2026-01-20T02:25:59-08:00",
          "author":{"@type":"Person","name":"Ana"}}</script>
        </head><body><div id="app"></div></body></html>
        """;

    private static MainContent Extract(string html, string url) =>
        Converter.ExtractMainContent(html, new ExtractOptions { BaseUrl = new Uri(url) });

    [Fact]
    public void Post_on_a_custom_domain_is_recognised_from_the_page()
    {
        var result = Extract(Post, "https://news.example.com/p/weekly-notes");

        Assert.Equal("substack", result.SiteAdapter);
        Assert.Equal(
            "The first paragraph of the post, long enough to read as the opening of an article.\n\n***\n\nThe second paragraph.",
            result.Markdown.Trim());
        Assert.Equal("Weekly notes", result.Title);
        Assert.Equal("What changed this week", result.Description);
    }

    [Theory]
    [InlineData("https://news.example.com/about")]
    [InlineData("https://news.example.com/weekly-notes")]
    public void Other_paths_are_left_to_scoring(string url) =>
        Assert.Null(Extract(Post, url).SiteAdapter);

    [Fact]
    public void Post_path_without_substack_is_left_to_scoring() =>
        Assert.Null(Extract(Post.Replace("substackcdn.com", "cdn.example.com"), "https://news.example.com/p/weekly-notes").SiteAdapter);

    [Fact]
    public void Note_in_a_feed_takes_the_first_card_and_its_images()
    {
        var result = Extract(NoteFeed, "https://substack.com/@ana/note/c-1");

        Assert.Equal("substack", result.SiteAdapter);
        Assert.Equal(
            "The note we want.\n\n![first](https://substack.com/a.jpg)![second](https://substack.com/b.jpg)",
            result.Markdown.Trim());
        Assert.Equal("Ana", result.Author);
        Assert.Equal("Substack", result.SiteName);
    }

    [Fact]
    public void Note_with_one_image_uses_the_full_size_og_image()
    {
        var html = NoteFeed.Replace("<img src=\"/b.jpg\" alt=\"second\">", "");

        var result = Extract(html, "https://substack.com/@ana/note/c-1");

        Assert.EndsWith("![first](https://cdn.example.com/full.jpg)", result.Markdown.Trim());
    }

    [Fact]
    public void Note_without_rendered_markup_is_built_from_its_schema_org_data()
    {
        var result = Extract(NoteData, "https://substack.com/@ana/note/c-1");

        Assert.Equal("substack", result.SiteAdapter);
        Assert.Equal("First paragraph.\n\nSecond paragraph.", result.Markdown.Trim());
        Assert.Equal("Ana", result.Author);
        Assert.Equal("2026-01-20T02:25:59-08:00", result.Published);
    }

    [Fact]
    public void Can_be_turned_off_with_the_other_built_in_adapters()
    {
        var result = Converter.ExtractMainContent(NoteFeed, new ExtractOptions
        {
            BaseUrl = new Uri("https://substack.com/@ana/note/c-1"),
            BuiltInSiteAdapters = false,
        });

        Assert.Null(result.SiteAdapter);
    }
}
