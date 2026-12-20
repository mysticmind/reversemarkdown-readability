namespace ReverseMarkdown.Readability;

/// <summary>
/// A page property that <see cref="ExtractOptions.FrontMatter"/> can write. Each one is written
/// under the YAML key shown, and only when the page has a value for it.
/// </summary>
public enum FrontMatterField
{
    /// <summary><c>title</c>: <see cref="MainContent.Title"/>.</summary>
    Title,

    /// <summary><c>author</c>: <see cref="MainContent.Author"/>.</summary>
    Author,

    /// <summary>
    /// <c>published</c>: <see cref="MainContent.PublishedDate"/> in ISO 8601, as a timestamp in the
    /// page's own offset when the page gives a time of day (<c>2026-03-27T18:09:00-04:00</c>) and as
    /// a date otherwise (<c>2026-03-27</c>); <see cref="MainContent.Published"/> as found when it is
    /// not a recognizable date.
    /// </summary>
    Published,

    /// <summary><c>description</c>: <see cref="MainContent.Description"/>.</summary>
    Description,

    /// <summary><c>url</c>: <see cref="MainContent.Url"/>, or <see cref="ExtractOptions.BaseUrl"/> when the page names no URL.</summary>
    Url,

    /// <summary><c>site</c>: <see cref="MainContent.SiteName"/>.</summary>
    SiteName,

    /// <summary><c>domain</c>: <see cref="MainContent.Domain"/>.</summary>
    Domain,

    /// <summary><c>image</c>: <see cref="MainContent.Image"/>.</summary>
    Image,

    /// <summary><c>favicon</c>: <see cref="MainContent.Favicon"/>.</summary>
    Favicon,

    /// <summary><c>language</c>: <see cref="MainContent.Language"/>.</summary>
    Language,

    /// <summary><c>word_count</c>: <see cref="MainContent.WordCount"/>.</summary>
    WordCount,
}
