namespace ReverseMarkdown.Readability.Test;

public class FrontMatterTests
{
    private const string Page = """
        <html lang="en"><head>
        <title>Caching: A "Practical" Guide</title>
        <meta name="author" content="Sam Lee">
        <meta name="description" content="Five strategies.">
        <meta property="article:published_time" content="2026-03-14">
        <meta property="og:site_name" content="Example Blog">
        </head><body><article>
        <h1>Caching: A "Practical" Guide</h1>
        <p>The first paragraph has enough words in it to count as real content for the extractor, with a comma or two.</p>
        <p>The second paragraph adds more words, so the article clears the minimum length the extractor looks for.</p>
        </article></body></html>
        """;

    private static Converter Make(Config.MarkdownFlavor flavor) =>
        new(new Config { Flavor = flavor, Formatting = { OutputLineEnding = "\n" } });

    private static readonly Uri Url = new("https://blog.example.com/caching");

    [Theory]
    [InlineData(Config.MarkdownFlavor.GitHub)]
    [InlineData(Config.MarkdownFlavor.CommonMark)]
    [InlineData(Config.MarkdownFlavor.Pandoc)]
    [InlineData(Config.MarkdownFlavor.MultiMarkdown)]
    public void Writes_yaml_front_matter_in_every_flavor(Config.MarkdownFlavor flavor)
    {
        var markdown = Make(flavor).ExtractMainContent(Page, new ExtractOptions { BaseUrl = Url, FrontMatter = true }).Markdown;

        Assert.StartsWith(
            "---\n" +
            "title: \"Caching: A \\\"Practical\\\" Guide\"\n" +
            "author: \"Sam Lee\"\n" +
            "published: \"2026-03-14\"\n" +
            "description: \"Five strategies.\"\n" +
            "url: \"https://blog.example.com/caching\"\n" +
            "---\n\n" +
            "The first paragraph",
            markdown);

        // The flavor's own front matter is not written as well.
        Assert.Equal(1, CountOccurrences(markdown, "author"));
    }

    [Theory]
    [InlineData("2026-03-14", "2026-03-14")]
    [InlineData("March 14, 2026", "2026-03-14")]
    [InlineData("2026-03-14T09:30:00+05:30", "2026-03-14T09:30:00+05:30")]
    [InlineData("2026-03-14T23:30:00-08:00", "2026-03-14T23:30:00-08:00")]
    [InlineData("2026-03-14T00:15:00.123Z", "2026-03-14T00:15:00Z")]
    [InlineData("2026-03-14T09:30:00+00:00", "2026-03-14T09:30:00Z")]
    [InlineData("2026-03-14T09:30", "2026-03-14T09:30:00Z")]
    [InlineData("sometime last spring", "sometime last spring")]
    public void Published_is_written_in_iso_8601_keeping_the_time_when_the_page_gives_one(string published, string expected)
    {
        var page = Page.Replace("content=\"2026-03-14\"", $"content=\"{published}\"");

        var markdown = Make(Config.MarkdownFlavor.GitHub).ExtractMainContent(page, new ExtractOptions { FrontMatter = true }).Markdown;

        Assert.Contains($"\npublished: \"{expected}\"\n", markdown);
    }

    [Fact]
    public void Off_by_default_so_GitHub_writes_none()
    {
        var markdown = Make(Config.MarkdownFlavor.GitHub).ExtractMainContent(Page).Markdown;

        Assert.StartsWith("The first paragraph", markdown);
    }

    [Fact]
    public void Off_by_default_so_Pandoc_keeps_its_own()
    {
        var markdown = Make(Config.MarkdownFlavor.Pandoc).ExtractMainContent(Page).Markdown;

        Assert.StartsWith("---\ntitle: Caching", markdown);
    }

    [Fact]
    public void Writes_the_chosen_fields_in_order_and_skips_empty_ones()
    {
        var options = new ExtractOptions
        {
            BaseUrl = Url,
            FrontMatter = true,
            FrontMatterFields = [FrontMatterField.Domain, FrontMatterField.SiteName, FrontMatterField.Image, FrontMatterField.Language, FrontMatterField.WordCount],
        };

        var result = Make(Config.MarkdownFlavor.GitHub).ExtractMainContent(Page, options);

        Assert.StartsWith(
            "---\ndomain: \"blog.example.com\"\nsite: \"Example Blog\"\nlanguage: \"en\"\n" +
            $"word_count: {result.WordCount}\n---\n\n",
            result.Markdown);
    }

    [Fact]
    public void Writes_extra_keys_after_the_page_fields()
    {
        var options = new ExtractOptions
        {
            FrontMatter = true,
            FrontMatterFields = [FrontMatterField.Title],
        };
        options.FrontMatterExtra["tags"] = new[] { "clippings", "caching" };
        options.FrontMatterExtra["empty"] = Array.Empty<string>();
        options.FrontMatterExtra["read"] = false;
        options.FrontMatterExtra["rating"] = 4.5;
        options.FrontMatterExtra["created"] = new DateTimeOffset(2026, 12, 19, 8, 0, 0, TimeSpan.Zero);
        options.FrontMatterExtra["my key"] = "a\nb";
        options.FrontMatterExtra["skipped"] = null;

        var markdown = Make(Config.MarkdownFlavor.GitHub).ExtractMainContent(Page, options).Markdown;

        Assert.StartsWith(
            "---\n" +
            "title: \"Caching: A \\\"Practical\\\" Guide\"\n" +
            "tags:\n  - \"clippings\"\n  - \"caching\"\n" +
            "empty: []\n" +
            "read: false\n" +
            "rating: 4.5\n" +
            "created: \"2026-12-19T08:00:00.0000000+00:00\"\n" +
            "\"my key\": \"a\\nb\"\n" +
            "---\n\n",
            markdown);
        Assert.DoesNotContain("skipped", markdown);
    }

    [Fact]
    public void Uses_the_converter_line_ending()
    {
        var converter = new Converter(new Config
        {
            Flavor = Config.MarkdownFlavor.GitHub,
            Formatting = { OutputLineEnding = "\r\n" },
        });

        var markdown = converter.ExtractMainContent(Page, new ExtractOptions { FrontMatter = true }).Markdown;

        Assert.StartsWith("---\r\ntitle: ", markdown);
        Assert.Contains("---\r\n\r\nThe first paragraph", markdown);
    }

    [Fact]
    public void Document_carries_the_front_matter_so_rendering_it_again_gives_the_same_markdown()
    {
        var converter = Make(Config.MarkdownFlavor.GitHub);

        var result = converter.ExtractMainContent(Page, new ExtractOptions { FrontMatter = true });

        Assert.Equal("title", result.Document.Meta.FrontMatter[0].Key);
        Assert.Equal(result.Markdown, converter.Render(result.Document));
    }

    [Fact]
    public void No_fields_with_a_value_writes_no_block()
    {
        var markdown = Make(Config.MarkdownFlavor.GitHub)
            .ExtractMainContent(Page, new ExtractOptions { FrontMatter = true, FrontMatterFields = [] })
            .Markdown;

        Assert.DoesNotContain("---", markdown);
    }

    [Fact]
    public void Front_matter_alone_ends_at_the_closing_line()
    {
        var markdown = Make(Config.MarkdownFlavor.GitHub)
            .ExtractMainContent("<html><head><title>Empty</title></head><body></body></html>", new ExtractOptions { FrontMatter = true })
            .Markdown;

        Assert.Equal("---\ntitle: \"Empty\"\n---", markdown);
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + 1, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
