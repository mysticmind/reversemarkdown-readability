using AngleSharp.Dom;

namespace ReverseMarkdown.Readability.Test;

public class HookTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub });

    private const string Page = """
        <html><head><title>Hooks</title><meta name="author" content="Wrong Name"></head><body>
        <nav><a href="/">Home</a></nav>
        <article>
          <promo-box><p>Subscribe to our newsletter for weekly updates and offers.</p></promo-box>
          <p>The first paragraph has enough words in it to count as real content for the extractor, with a comma or two.</p>
          <p>The second paragraph adds more words, so the article clears the minimum length the extractor looks for.</p>
          <p><img src="/img/chart.png" alt="Chart"></p>
        </article></body></html>
        """;

    [Fact]
    public void OnDocumentParsed_changes_are_seen_by_content_and_metadata()
    {
        var options = new ExtractOptions
        {
            OnDocumentParsed = document =>
            {
                foreach (var promo in document.QuerySelectorAll("promo-box").ToList())
                {
                    promo.Remove();
                }

                document.QuerySelector("meta[name=author]")!.SetAttribute("content", "Right Name");
            },
        };

        var result = Converter.ExtractMainContent(Page, options);

        Assert.DoesNotContain("Subscribe", result.Markdown);
        Assert.Equal("Right Name", result.Author);
    }

    [Fact]
    public void OnDocumentParsed_runs_on_every_parse()
    {
        var calls = 0;
        Converter.ExtractMainContent(Page, new ExtractOptions { OnDocumentParsed = _ => calls++ });

        // Once for the metadata and once per extraction pass.
        Assert.True(calls >= 2, $"expected at least 2 calls, got {calls}");
    }

    [Fact]
    public void OnBeforeConvert_runs_once_on_the_cleaned_content()
    {
        var calls = 0;
        IElement? seen = null;
        var options = new ExtractOptions
        {
            OnBeforeConvert = content =>
            {
                calls++;
                seen = content;
                foreach (var image in content.QuerySelectorAll("img"))
                {
                    image.SetAttribute("src", "attachments/chart.png");
                }

                var note = content.Owner!.CreateElement("p");
                note.TextContent = "Clipped for later reading.";
                content.AppendChild(note);
            },
        };

        var plain = Converter.ExtractMainContent(Page);
        var result = Converter.ExtractMainContent(Page, options);

        Assert.Equal(1, calls);
        Assert.DoesNotContain("Home", seen!.TextContent);
        Assert.Contains("![Chart](attachments/chart.png)", result.Markdown);
        Assert.Contains("attachments/chart.png", result.Html);
        Assert.EndsWith("Clipped for later reading.", result.Text.Trim());
        Assert.Equal(plain.WordCount + 4, result.WordCount);
    }
}
