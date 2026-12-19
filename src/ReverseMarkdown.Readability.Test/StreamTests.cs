using System.Text;

namespace ReverseMarkdown.Readability.Test;

public class StreamTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub });

    private const string Page = """
        <html><head><title>Café notes</title><meta name="author" content="Zoë"></head><body>
        <nav><a href="/">Home</a></nav>
        <article>
          <p>The first paragraph has enough words in it to count as real content for the café extractor, with a comma.</p>
          <p>The second paragraph adds more words, so the article clears the minimum length the extractor looks for.</p>
        </article></body></html>
        """;

    [Fact]
    public void Stream_gives_the_same_result_as_a_string()
    {
        var options = new ExtractOptions { BaseUrl = new Uri("https://example.com/notes"), FrontMatter = true };
        var expected = Converter.ExtractMainContent(Page, options);

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Page));
        var actual = Converter.ExtractMainContent(stream, options);

        Assert.Equal(expected.Markdown, actual.Markdown);
        Assert.Equal(expected.Html, actual.Html);
        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.Author, actual.Author);
        Assert.Equal(expected.WordCount, actual.WordCount);
    }

    [Fact]
    public async Task Async_stream_gives_the_same_result_as_a_string()
    {
        var expected = Converter.ExtractMainContent(Page);

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Page));
        var actual = await Converter.ExtractMainContentAsync(stream);

        Assert.Equal(expected.Markdown, actual.Markdown);
        Assert.Equal("Zoë", actual.Author);
    }

    [Fact]
    public void Decodes_using_the_meta_charset()
    {
        var html = Page.Replace("<head>", "<head><meta charset=\"windows-1252\">");
        var bytes = CodePagesEncoding().GetBytes(html);

        var result = Converter.ExtractMainContent(new MemoryStream(bytes));

        Assert.Equal("Café notes", result.Title);
        Assert.Equal("Zoë", result.Author);
        Assert.Contains("café extractor", result.Markdown);
    }

    [Fact]
    public void Decodes_using_a_byte_order_mark()
    {
        var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(Page)).ToArray();

        var result = Converter.ExtractMainContent(new MemoryStream(bytes));

        Assert.Equal("Café notes", result.Title);
    }

    [Fact]
    public async Task Async_honours_cancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Converter.ExtractMainContentAsync(new MemoryStream(Encoding.UTF8.GetBytes(Page)), cancellationToken: cts.Token));
    }

    [Fact]
    public void Leaves_the_stream_open()
    {
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(Page));

        Converter.ExtractMainContent(stream);

        Assert.True(stream.CanRead);
    }

    [Fact]
    public void Rejects_null_and_unreadable_streams()
    {
        Assert.Throws<ArgumentNullException>(() => Converter.ExtractMainContent((Stream)null!));

        var closed = new MemoryStream();
        closed.Dispose();
        Assert.Throws<ArgumentException>(() => Converter.ExtractMainContent(closed));
    }

    private static Encoding CodePagesEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252);
    }
}
