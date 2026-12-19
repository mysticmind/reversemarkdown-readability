using System;
using System.Collections.Generic;
using AngleSharp.Dom;

namespace ReverseMarkdown.Readability;

/// <summary>
/// Options for <see cref="ReadabilityExtensions.ExtractMainContent(Converter, string, ExtractOptions?)"/>.
/// The defaults suit most article-style pages; every removal pass can be switched off.
/// </summary>
public sealed class ExtractOptions
{
    /// <summary>
    /// The page's URL. Used to resolve relative links and image sources to absolute URLs, and as
    /// the source of <see cref="MainContent.Domain"/>. When not set, a <c>&lt;base href&gt;</c>,
    /// canonical link or <c>og:url</c> in the page is used instead.
    /// </summary>
    public Uri? BaseUrl { get; set; }

    /// <summary>
    /// A CSS selector for the content element. When it matches, scoring is skipped and that
    /// element is used as the main content. The escape hatch for pages the heuristics get wrong.
    /// </summary>
    public string? ContentSelector { get; set; }

    /// <summary>
    /// Site adapters to try, in order, before content scoring. The first that returns a result
    /// supplies the content. Skipped when <see cref="ContentSelector"/> is set.
    /// </summary>
    public IList<SiteAdapter> SiteAdapters { get; } = new List<SiteAdapter>();

    /// <summary>
    /// Try the built-in site adapters after <see cref="SiteAdapters"/>: GitHub issues and pull
    /// requests. Default true.
    /// </summary>
    public bool BuiltInSiteAdapters { get; set; } = true;

    /// <summary>Extra CSS selectors to remove from the content, on top of the built-in ones.</summary>
    public IList<string> RemoveSelectors { get; } = new List<string>();

    /// <summary>
    /// CSS selectors for elements that must never be removed by any pass, for example a
    /// <c>.byline</c> you want to keep.
    /// </summary>
    public IList<string> KeepSelectors { get; } = new List<string>();

    /// <summary>Remove elements hidden with inline styles, <c>hidden</c> or <c>aria-hidden</c>. Default true.</summary>
    public bool RemoveHiddenElements { get; set; } = true;

    /// <summary>Remove elements matched by the built-in exact selectors (nav, ads, share bars...). Default true.</summary>
    public bool RemoveExactSelectors { get; set; } = true;

    /// <summary>
    /// Remove elements whose class or id contains a clutter keyword (<c>sidebar</c>, <c>share</c>,
    /// <c>related</c>, <c>cookie</c>...). Default true.
    /// </summary>
    public bool RemovePartialSelectors { get; set; } = true;

    /// <summary>
    /// Remove blocks inside the content that score as navigation or boilerplate (link lists,
    /// "subscribe" boxes, copyright lines). Default true.
    /// </summary>
    public bool RemoveLowScoring { get; set; } = true;

    /// <summary>Remove all images from the content. Default false.</summary>
    public bool RemoveImages { get; set; }

    /// <summary>
    /// Drop the first heading of the content when it repeats the page title, since the title is
    /// returned separately in <see cref="MainContent.Title"/>. Default true.
    /// </summary>
    public bool RemoveTitleHeading { get; set; } = true;

    /// <summary>
    /// Start <see cref="MainContent.Markdown"/> with a YAML front matter block (between <c>---</c>
    /// lines) holding the page's metadata, in every Markdown flavor. Default false.
    /// </summary>
    /// <remarks>
    /// When off, the Pandoc and MultiMarkdown flavors still write their own front matter (title,
    /// author, date and description), and the other flavors write none. When on, this block
    /// replaces theirs. It is added to the Markdown string only: rendering
    /// <see cref="MainContent.Document"/> again does not include it.
    /// </remarks>
    public bool FrontMatter { get; set; }

    /// <summary>
    /// The page properties <see cref="FrontMatter"/> writes, in this order. A property the page has
    /// no value for is left out. Default: title, author, published, description, url.
    /// </summary>
    public IList<FrontMatterField> FrontMatterFields { get; set; } = new List<FrontMatterField>
    {
        FrontMatterField.Title,
        FrontMatterField.Author,
        FrontMatterField.Published,
        FrontMatterField.Description,
        FrontMatterField.Url,
    };

    /// <summary>
    /// Extra keys <see cref="FrontMatter"/> writes after the page properties, for example
    /// <c>tags</c> or <c>created</c>. A value can be a string, a number, a boolean, or a sequence
    /// of strings (written as a YAML list). A <c>null</c> value is left out.
    /// </summary>
    public IDictionary<string, object?> FrontMatterExtra { get; } = new Dictionary<string, object?>();

    /// <summary>
    /// Moves every heading in the content this many levels down (positive) or up (negative),
    /// staying within H1 to H6. For example 1 turns H1 into H2 and H2 into H3, so a clipped note
    /// can keep H1 for its own title. Default 0. Must be between -5 and 5.
    /// </summary>
    public int HeadingOffset
    {
        get => _headingOffset;
        set => _headingOffset = value is >= -5 and <= 5
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), value, "HeadingOffset must be between -5 and 5.");
    }

    private int _headingOffset;

    /// <summary>
    /// Record every removal and the content-selection decision in <see cref="MainContent.Diagnostics"/>.
    /// Default false. Turn it on to see why a page came out wrong.
    /// </summary>
    public bool Diagnostics { get; set; }

    /// <summary>
    /// Called with the parsed page before any cleanup, to fix up markup the heuristics get wrong:
    /// unwrap a custom element, drop a known banner, correct a meta tag. Changes here are seen by
    /// the metadata and by content selection.
    /// </summary>
    /// <remarks>
    /// The page is parsed more than once (once for the metadata, and again for each extraction
    /// pass, which can be retried with gentler settings), and this runs on every parse. Keep it
    /// free of side effects outside the document.
    /// </remarks>
    public Action<IDocument>? OnDocumentParsed { get; set; }

    /// <summary>
    /// Called once with the chosen, cleaned content element, just before it is converted to
    /// Markdown. Changes here show up in <see cref="MainContent.Markdown"/>,
    /// <see cref="MainContent.Html"/>, <see cref="MainContent.Text"/> and
    /// <see cref="MainContent.WordCount"/>.
    /// </summary>
    public Action<IElement>? OnBeforeConvert { get; set; }

    /// <summary>
    /// Rewrites the URL of every image, video and audio file in the content, for example to point
    /// at a local copy for offline reading. Return the new URL, or <c>null</c> to keep the
    /// original. Runs after <see cref="OnBeforeConvert"/>, once for each place a URL appears.
    /// </summary>
    /// <remarks>
    /// <see cref="MainContent.Assets"/> still lists the original URLs, the ones to download.
    /// </remarks>
    public Func<Asset, string?>? RewriteAssetUrl { get; set; }
}
