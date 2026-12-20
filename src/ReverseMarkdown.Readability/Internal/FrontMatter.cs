using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ReverseMarkdown.Readability.Internal;

// Writes the YAML front matter block for ExtractOptions.FrontMatter. Strings are always written
// double-quoted, so titles with colons, quotes or a leading '#' stay valid YAML.
internal static class FrontMatterWriter
{
    public static string Write(MainContent content, ExtractOptions options, string newline)
    {
        var yaml = new StringBuilder();
        yaml.Append("---").Append(newline);

        foreach (var field in options.FrontMatterFields)
        {
            var (key, value) = Field(content, options, field);
            if (value is not null)
            {
                AppendEntry(yaml, key, value, newline);
            }
        }

        foreach (var pair in options.FrontMatterExtra)
        {
            if (pair.Value is not null && !string.IsNullOrWhiteSpace(pair.Key))
            {
                AppendEntry(yaml, pair.Key, pair.Value, newline);
            }
        }

        yaml.Append("---").Append(newline);
        return yaml.ToString();
    }

    private static (string Key, object? Value) Field(MainContent content, ExtractOptions options, FrontMatterField field) => field switch
    {
        FrontMatterField.Title => ("title", Text(content.Title)),
        FrontMatterField.Author => ("author", Text(content.Author)),
        FrontMatterField.Published => ("published", Text(content.Published)),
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

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value!.Trim();

    private static void AppendEntry(StringBuilder yaml, string key, object value, string newline)
    {
        AppendKey(yaml, key.Trim());
        yaml.Append(':');

        if (value is IEnumerable sequence and not string)
        {
            var any = false;
            foreach (var item in sequence)
            {
                if (item is null)
                {
                    continue;
                }

                yaml.Append(newline).Append("  - ");
                AppendScalar(yaml, item);
                any = true;
            }

            if (!any)
            {
                yaml.Append(" []");
            }

            yaml.Append(newline);
            return;
        }

        yaml.Append(' ');
        AppendScalar(yaml, value);
        yaml.Append(newline);
    }

    private static void AppendKey(StringBuilder yaml, string key)
    {
        if (IsPlainKey(key))
        {
            yaml.Append(key);
        }
        else
        {
            AppendQuoted(yaml, key);
        }
    }

    private static bool IsPlainKey(string key)
    {
        if (key.Length == 0 || !(char.IsLetter(key[0]) || key[0] == '_'))
        {
            return false;
        }

        foreach (var c in key)
        {
            if (!(c < 128 && (char.IsLetterOrDigit(c) || c == '_' || c == '-')))
            {
                return false;
            }
        }

        return true;
    }

    private static void AppendScalar(StringBuilder yaml, object value)
    {
        switch (value)
        {
            case bool b:
                yaml.Append(b ? "true" : "false");
                break;
            case byte or sbyte or short or ushort or int or uint or long or ulong or decimal:
                yaml.Append(((IFormattable)value).ToString(null, CultureInfo.InvariantCulture));
                break;
            case float or double:
                var d = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                var number = d.ToString("R", CultureInfo.InvariantCulture);
                // NaN and infinities have no plain YAML spelling that every reader accepts.
                if (double.IsNaN(d) || double.IsInfinity(d))
                {
                    AppendQuoted(yaml, number);
                }
                else
                {
                    yaml.Append(number);
                }

                break;
            case DateTimeOffset dto:
                AppendQuoted(yaml, dto.ToString("o", CultureInfo.InvariantCulture));
                break;
            case DateTime dt:
                AppendQuoted(yaml, dt.ToString("o", CultureInfo.InvariantCulture));
                break;
            default:
                AppendQuoted(yaml, Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
                break;
        }
    }

    // YAML double-quoted scalars use the same escapes as JSON strings.
    private static void AppendQuoted(StringBuilder yaml, string text)
    {
        yaml.Append('"');
        foreach (var c in text)
        {
            switch (c)
            {
                case '"': yaml.Append("\\\""); break;
                case '\\': yaml.Append("\\\\"); break;
                case '\n': yaml.Append("\\n"); break;
                case '\r': yaml.Append("\\r"); break;
                case '\t': yaml.Append("\\t"); break;
                default:
                    if (char.IsControl(c))
                    {
                        yaml.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        yaml.Append(c);
                    }

                    break;
            }
        }

        yaml.Append('"');
    }
}
