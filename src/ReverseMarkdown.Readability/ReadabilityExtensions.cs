using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ReverseMarkdown.Readability.Internal;

namespace ReverseMarkdown.Readability;

/// <summary>
/// Reader View-style main-content extraction for <see cref="Converter"/>.
/// </summary>
public static class ReadabilityExtensions
{
    /// <summary>
    /// Extracts the main content of a web page (the article, without navigation, ads, sidebars,
    /// cookie banners and other page furniture) and converts it to Markdown, along with the page's
    /// metadata. This is main-content extraction in the spirit of Firefox Reader View
    /// (Readability) and Defuddle.
    /// </summary>
    /// <param name="converter">The converter whose <see cref="Converter.Config"/> (flavor and
    /// options) is used for the Markdown. Its preprocessing steps run on the extracted content.</param>
    /// <param name="html">The full HTML of the page.</param>
    /// <param name="options">Extraction options, or <c>null</c> for the defaults.</param>
    /// <returns>The main content as Markdown, HTML and text, plus title, author, date and other metadata.</returns>
    public static MainContent ExtractMainContent(this Converter converter, string html, ExtractOptions? options = null)
    {
        if (converter is null)
        {
            throw new ArgumentNullException(nameof(converter));
        }

        if (html is null)
        {
            throw new ArgumentNullException(nameof(html));
        }

        return MainContentExtractor.Extract(converter, html, options ?? new ExtractOptions());
    }

    /// <summary>
    /// Extracts the main content of a web page read from a stream, such as an
    /// <c>HttpClient</c> response, without first reading it into a string yourself.
    /// </summary>
    /// <remarks>
    /// The text encoding comes from a byte order mark or the page's <c>&lt;meta charset&gt;</c>,
    /// otherwise UTF-8. When a server names the encoding only in its <c>Content-Type</c> header,
    /// read the page as a string and use the string overload. The stream is read to its end and
    /// left open.
    /// </remarks>
    /// <param name="converter">The converter whose <see cref="Converter.Config"/> is used for the Markdown.</param>
    /// <param name="html">A readable stream holding the full HTML of the page.</param>
    /// <param name="options">Extraction options, or <c>null</c> for the defaults.</param>
    /// <returns>The main content as Markdown, HTML and text, plus title, author, date and other metadata.</returns>
    public static MainContent ExtractMainContent(this Converter converter, Stream html, ExtractOptions? options = null)
    {
        Validate(converter, html);
        return MainContentExtractor.Extract(converter, html, options ?? new ExtractOptions());
    }

    /// <summary>
    /// Reads a web page from a stream asynchronously, then extracts its main content. Reading is
    /// asynchronous; the extraction itself is CPU work and runs synchronously once the page is read.
    /// </summary>
    /// <remarks>
    /// Encoding works as in <see cref="ExtractMainContent(Converter, Stream, ExtractOptions?)"/>.
    /// The stream is read to its end and left open.
    /// </remarks>
    /// <param name="converter">The converter whose <see cref="Converter.Config"/> is used for the Markdown.</param>
    /// <param name="html">A readable stream holding the full HTML of the page.</param>
    /// <param name="options">Extraction options, or <c>null</c> for the defaults.</param>
    /// <param name="cancellationToken">Cancels reading the stream.</param>
    /// <returns>The main content as Markdown, HTML and text, plus title, author, date and other metadata.</returns>
    public static Task<MainContent> ExtractMainContentAsync(
        this Converter converter, Stream html, ExtractOptions? options = null, CancellationToken cancellationToken = default)
    {
        Validate(converter, html);
        return MainContentExtractor.ExtractAsync(converter, html, options ?? new ExtractOptions(), cancellationToken);
    }

    private static void Validate(Converter converter, Stream html)
    {
        if (converter is null)
        {
            throw new ArgumentNullException(nameof(converter));
        }

        if (html is null)
        {
            throw new ArgumentNullException(nameof(html));
        }

        if (!html.CanRead)
        {
            throw new ArgumentException("The stream must be readable.", nameof(html));
        }
    }
}
