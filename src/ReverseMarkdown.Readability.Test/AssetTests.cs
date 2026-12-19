namespace ReverseMarkdown.Readability.Test;

public class AssetTests
{
    private static readonly Converter Converter = new(new Config { Flavor = Config.MarkdownFlavor.GitHub });
    private static readonly Uri Url = new("https://example.com/posts/media");

    private const string Page = """
        <html><head><title>Media</title></head><body>
        <nav><a href="/"><img src="/logo.png" alt="Logo"></a></nav>
        <article>
          <p>The first paragraph has enough words in it to count as real content for the extractor, with a comma or two.</p>
          <p><img src="data:image/gif;base64,R0lGOD" data-src="/img/lazy.jpg" alt="Lazy"></p>
          <p>The second paragraph adds more words, so the article clears the minimum length the extractor looks for.</p>
          <p><img src="img/chart.png" srcset="img/chart.png 1x, img/chart@2x.png 2x" alt="Chart"></p>
          <p><img src="img/chart.png" alt="Chart again"></p>
          <p><img src="data:image/png;base64,iVBORw0KGgo=" alt="Inline"></p>
          <video poster="/media/poster.jpg" controls><source src="/media/clip.mp4" type="video/mp4"></video>
          <audio src="https://cdn.example.com/episode.mp3" controls></audio>
          <p>A third paragraph keeps going so that the media blocks sit well inside the article body.</p>
        </article></body></html>
        """;

    [Fact]
    public void Lists_the_media_in_the_content_once_each_with_absolute_urls()
    {
        var result = Converter.ExtractMainContent(Page, new ExtractOptions { BaseUrl = Url });

        Assert.Equal(
            [
                (AssetKind.Image, "https://example.com/img/lazy.jpg", "Lazy"),
                (AssetKind.Image, "https://example.com/posts/img/chart.png", "Chart"),
                (AssetKind.Image, "https://example.com/media/poster.jpg", null),
                (AssetKind.Video, "https://example.com/media/clip.mp4", null),
                (AssetKind.Audio, "https://cdn.example.com/episode.mp3", null),
            ],
            result.Assets.Select(a => (a.Kind, a.Url, a.Alt)));
    }

    [Fact]
    public void Rewrites_urls_in_the_output_but_lists_the_originals()
    {
        var seen = new List<string>();
        var options = new ExtractOptions
        {
            BaseUrl = Url,
            RewriteAssetUrl = asset =>
            {
                seen.Add(asset.Url);
                return asset.Kind == AssetKind.Image
                    ? "attachments/" + asset.Url.Substring(asset.Url.LastIndexOf('/') + 1)
                    : null;
            },
        };

        var result = Converter.ExtractMainContent(Page, options);

        Assert.Contains("![Chart](attachments/chart.png)", result.Markdown);
        Assert.Contains("![Lazy](attachments/lazy.jpg)", result.Markdown);
        Assert.DoesNotContain("chart@2x", result.Html);
        Assert.Contains("https://example.com/media/clip.mp4", result.Html);
        Assert.Contains("https://example.com/posts/img/chart.png", result.Assets.Select(a => a.Url));
        // Called for each place a URL appears, including the repeated chart.
        Assert.Equal(2, seen.Count(u => u.EndsWith("chart.png")));
        Assert.DoesNotContain(seen, u => u.StartsWith("data:"));
    }

    [Fact]
    public void Without_a_base_url_relative_urls_are_listed_as_written()
    {
        var result = Converter.ExtractMainContent(Page);

        Assert.Contains("img/chart.png", result.Assets.Select(a => a.Url));
    }
}
