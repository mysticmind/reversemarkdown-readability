using System;
using System.Collections.Generic;
using System.Globalization;

namespace ReverseMarkdown.Readability.Internal;

// The entries for ExtractOptions.FrontMatter. ReverseMarkdown's renderer writes them as YAML:
// strings double-quoted, numbers and booleans plain, dates ISO 8601, sequences as lists.
internal static class FrontMatter
{
    public static void Fill(IList<KeyValuePair<string, object?>> entries, MainContent content, ExtractOptions options)
    {
        foreach (var field in options.FrontMatterFields)
        {
            var (key, value) = Field(content, options, field);
            if (value is not null)
            {
                entries.Add(new(key, value));
            }
        }

        foreach (var pair in options.FrontMatterExtra)
        {
            if (pair.Value is not null && !string.IsNullOrWhiteSpace(pair.Key))
            {
                entries.Add(new(pair.Key, pair.Value));
            }
        }
    }

    private static (string Key, object? Value) Field(MainContent content, ExtractOptions options, FrontMatterField field) => field switch
    {
        FrontMatterField.Title => ("title", Text(content.Title)),
        FrontMatterField.Author => ("author", Text(content.Author)),
        FrontMatterField.Published => ("published", Published(content)),
        FrontMatterField.Description => ("description", Text(content.Description)),
        // A clipped page often has no canonical link; the URL the caller fetched is the next best source.
        FrontMatterField.Url => ("url", Text(content.Url) ?? options.BaseUrl?.AbsoluteUri),
        FrontMatterField.SiteName => ("site", Text(content.SiteName)),
        FrontMatterField.Domain => ("domain", Text(content.Domain)),
        FrontMatterField.Image => ("image", Text(content.Image)),
        FrontMatterField.Favicon => ("favicon", Text(content.Favicon)),
        FrontMatterField.Language => ("language", Text(content.Language)),
        FrontMatterField.WordCount => ("word_count", content.WordCount),
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown front matter field."),
    };

    // ISO 8601: a timestamp when the page gives a time of day, kept in the page's own offset
    // ("2026-03-27T18:09:00-04:00", or "Z" for UTC), and a date (yyyy-MM-dd) when it gives only a
    // date. A date that cannot be parsed is written as found.
    private static string? Published(MainContent content)
    {
        if (content.PublishedDate is not { } date)
        {
            return Text(content.Published);
        }

        if (!content.Published!.Contains(':'))
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        var timestamp = date.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        return date.Offset == TimeSpan.Zero
            ? timestamp + "Z"
            : timestamp + date.ToString("zzz", CultureInfo.InvariantCulture);
    }

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value!.Trim();
}
