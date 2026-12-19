namespace ReverseMarkdown.Readability.Test;

public class HeadingOffsetTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub, Formatting = { OutputLineEnding = "\n" } });

    private const string Page = """
        <html><head><title>Guide</title></head><body><article>
        <p>The first paragraph has enough words in it to count as real content for the extractor, with a comma or two.</p>
        <h1 id="setup">Setup</h1>
        <p>The second paragraph adds more words, so the article clears the minimum length the extractor looks for.</p>
        <h2>Install <em>now</em></h2>
        <p>A third paragraph keeps the sections apart so each heading has some text under it to read.</p>
        <h6>Fine print</h6>
        <p>The last paragraph closes the article with a few more words for good measure and balance.</p>
        </article></body></html>
        """;

    [Fact]
    public void Positive_offset_moves_headings_down_and_stops_at_h6()
    {
        var result = Converter.ExtractMainContent(Page, new ExtractOptions { HeadingOffset = 1 });

        Assert.Contains("\n## Setup\n", result.Markdown);
        Assert.Contains("\n### Install *now*\n", result.Markdown);
        Assert.Contains("\n###### Fine print\n", result.Markdown);
        Assert.Contains("<h2 id=\"setup\">Setup</h2>", result.Html);
    }

    [Fact]
    public void Negative_offset_moves_headings_up_and_stops_at_h1()
    {
        var result = Converter.ExtractMainContent(Page, new ExtractOptions { HeadingOffset = -1 });

        Assert.Contains("\n# Setup\n", result.Markdown);
        Assert.Contains("\n# Install *now*\n", result.Markdown);
        Assert.Contains("\n##### Fine print\n", result.Markdown);
    }

    [Fact]
    public void OnBeforeConvert_sees_the_shifted_headings()
    {
        string? first = null;
        Converter.ExtractMainContent(Page, new ExtractOptions
        {
            HeadingOffset = 2,
            OnBeforeConvert = content => first = content.QuerySelector("h1, h2, h3, h4, h5, h6")!.LocalName,
        });

        Assert.Equal("h3", first);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(-6)]
    public void Rejects_offsets_outside_minus_five_to_five(int offset) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ExtractOptions { HeadingOffset = offset });
}
