namespace ReverseMarkdown.Readability.Test;

public class SrcsetTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub, Formatting = { OutputLineEnding = "\n" } });

    private static string Page(string image) => $"""
        <html><head><title>Photos</title></head><body><article>
        <p>The first paragraph has enough words in it to count as real content for the extractor, with a comma or two.</p>
        <p>{image}</p>
        <p>The second paragraph adds more words, so the article clears the minimum length the extractor looks for.</p>
        </article></body></html>
        """;

    [Theory]
    [InlineData(
        """<img src="data:image/gif;base64,R0lGOD" srcset="https://cdn.example.com/w_300,c_fill/a.jpg 1x, https://cdn.example.com/w_600,c_fill/a.jpg 2x" alt="Photo">""",
        "https://cdn.example.com/w_600,c_fill/a.jpg")]
    [InlineData(
        """<img src="" data-srcset="https://cdn.example.com/w_300,c_fill/a.jpg 300w, https://cdn.example.com/w_900,c_fill/a.jpg 900w" alt="Photo">""",
        "https://cdn.example.com/w_900,c_fill/a.jpg")]
    [InlineData(
        """<img src="" srcset="https://example.com/small.jpg 1x,https://example.com/large.jpg 2x" alt="Photo">""",
        "https://example.com/large.jpg")]
    [InlineData(
        """<img src="" srcset="https://example.com/only.jpg" alt="Photo">""",
        "https://example.com/only.jpg")]
    [InlineData(
        """<img src="data:image/gif;base64,R0lGOD" srcset="data:image/gif;base64,R0lGOD 1w" data-srcset="https://example.com/a-600.jpg 600w, https://example.com/a-1200.jpg 1200w" alt="Photo">""",
        "https://example.com/a-1200.jpg")]
    [InlineData(
        """<img src="data:image/gif;base64,R0lGOD" srcset="data:image/gif;base64,R0lGOD 1w" data-lazy-srcset="https://example.com/b-600.jpg 600w, https://example.com/b-1200.jpg 1200w" alt="Photo">""",
        "https://example.com/b-1200.jpg")]
    public void Placeholder_image_takes_the_largest_whole_url_from_srcset(string image, string expected)
    {
        var result = Converter.ExtractMainContent(Page(image));

        Assert.Contains($"![Photo]({expected})", result.Markdown);
    }

    [Theory]
    [InlineData("a.png 1x, b.png 2x", new[] { "a.png|1x", "b.png|2x" })]
    [InlineData("w_300,c_fill/a.png 1x, w_600,c_fill/a.png 2x", new[] { "w_300,c_fill/a.png|1x", "w_600,c_fill/a.png|2x" })]
    [InlineData("a.png, b.png 2x", new[] { "a.png|", "b.png|2x" })]
    [InlineData("a.png,b.png 2x", new[] { "a.png,b.png|2x" })]
    [InlineData("data:image/png;base64,AAA= 1x", new[] { "data:image/png;base64,AAA=|1x" })]
    [InlineData("  ,, ", new string[0])]
    public void Srcset_is_parsed_as_the_html_spec_does(string srcset, string[] expected)
    {
        var actual = Internal.Srcset.Parse(srcset).Select(c => c.Url + "|" + c.Descriptor);

        Assert.Equal(expected, actual);
    }
}
