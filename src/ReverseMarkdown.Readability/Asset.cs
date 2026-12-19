namespace ReverseMarkdown.Readability;

/// <summary>The kind of a media file the main content refers to.</summary>
public enum AssetKind
{
    /// <summary>An image: an <c>&lt;img&gt;</c> source or a video's poster.</summary>
    Image,

    /// <summary>A video: a <c>&lt;video&gt;</c> source.</summary>
    Video,

    /// <summary>An audio file: an <c>&lt;audio&gt;</c> source.</summary>
    Audio,
}

/// <summary>A media file the main content refers to, listed in <see cref="MainContent.Assets"/>.</summary>
public sealed class Asset
{
    internal Asset(AssetKind kind, string url, string? alt)
    {
        Kind = kind;
        Url = url;
        Alt = alt;
    }

    /// <summary>Whether this is an image, a video or an audio file.</summary>
    public AssetKind Kind { get; }

    /// <summary>
    /// The URL as it appears in the page, made absolute when the page's URL is known. Inline
    /// <c>data:</c> URLs are not listed.
    /// </summary>
    public string Url { get; }

    /// <summary>The image's alt text, when it has one.</summary>
    public string? Alt { get; }
}
