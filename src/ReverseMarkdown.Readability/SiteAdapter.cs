using System;
using AngleSharp.Dom;

namespace ReverseMarkdown.Readability;

/// <summary>
/// Extracts the content of pages from one site or platform, where generic article scoring falls
/// short: issue threads, Q&amp;A pages, forums, documentation platforms. Register adapters in
/// <see cref="ExtractOptions.SiteAdapters"/>.
/// </summary>
/// <remarks>
/// An adapter is tried before content scoring. It returns <c>null</c> for pages it does not handle,
/// usually after a quick check of <see cref="SiteAdapterContext.Url"/>. When it returns a result,
/// its content skips the generic removal passes; links and images are still made absolute, and
/// <see cref="ExtractOptions.HeadingOffset"/>, <see cref="ExtractOptions.OnBeforeConvert"/> and
/// <see cref="ExtractOptions.RewriteAssetUrl"/> still apply. Adapters must be safe to call from
/// several threads at once.
/// </remarks>
public abstract class SiteAdapter
{
    /// <summary>A short name for the adapter, reported in <see cref="MainContent.SiteAdapter"/>.</summary>
    public abstract string Name { get; }

    /// <summary>
    /// Extracts the page's content, or returns <c>null</c> when this adapter does not handle it.
    /// </summary>
    public abstract SiteContent? Extract(SiteAdapterContext context);
}

/// <summary>What a <see cref="SiteAdapter"/> gets to work with.</summary>
public sealed class SiteAdapterContext
{
    internal SiteAdapterContext(IDocument document, Uri? url, ExtractOptions options)
    {
        Document = document;
        Url = url;
        Options = options;
    }

    /// <summary>
    /// The parsed page, after <see cref="ExtractOptions.OnDocumentParsed"/> and before any cleanup.
    /// The adapter may change it.
    /// </summary>
    public IDocument Document { get; }

    /// <summary>
    /// The page's URL: <see cref="ExtractOptions.BaseUrl"/>, or else one the page names
    /// (<c>&lt;base href&gt;</c>, canonical link or <c>og:url</c>). <c>null</c> when none is known.
    /// </summary>
    public Uri? Url { get; }

    /// <summary>The options of this extraction.</summary>
    public ExtractOptions Options { get; }
}

/// <summary>The content a <see cref="SiteAdapter"/> extracted, and any metadata it knows better.</summary>
public sealed class SiteContent
{
    /// <summary>Creates a result from the element holding the content.</summary>
    /// <param name="content">The content element. It may be an element of the page, or one the
    /// adapter built with <see cref="IDocument.CreateElement(string)"/> on
    /// <see cref="SiteAdapterContext.Document"/>.</param>
    public SiteContent(IElement content)
    {
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    /// <summary>The element holding the content.</summary>
    public IElement Content { get; }

    /// <summary>Replaces <see cref="MainContent.Title"/> when set.</summary>
    public string? Title { get; set; }

    /// <summary>Replaces <see cref="MainContent.Author"/> when set.</summary>
    public string? Author { get; set; }

    /// <summary>
    /// Replaces <see cref="MainContent.Published"/> when set; <see cref="MainContent.PublishedDate"/>
    /// is parsed from it.
    /// </summary>
    public string? Published { get; set; }

    /// <summary>Replaces <see cref="MainContent.Description"/> when set.</summary>
    public string? Description { get; set; }

    /// <summary>Replaces <see cref="MainContent.SiteName"/> when set.</summary>
    public string? SiteName { get; set; }

    /// <summary>Replaces <see cref="MainContent.Image"/> when set.</summary>
    public string? Image { get; set; }
}
