using System;
using System.Collections.Generic;
using AngleSharp.Dom;

namespace ReverseMarkdown.Readability.Internal;

// Finds the media files the content refers to: the attributes that hold their URLs, the list
// returned in MainContent.Assets, and the optional URL rewrite.
internal static class Assets
{
    // Every element and attribute that holds a media URL, in document order.
    public static IEnumerable<(IElement Element, string Attribute)> Sources(IElement content)
    {
        foreach (var element in content.QuerySelectorAll("img[src], video[src], video[poster], audio[src], video source[src], audio source[src]"))
        {
            switch (element.LocalName)
            {
                case "img":
                case "audio":
                    yield return (element, "src");
                    break;
                case "video":
                    if (element.HasAttribute("poster"))
                    {
                        yield return (element, "poster");
                    }

                    if (element.HasAttribute("src"))
                    {
                        yield return (element, "src");
                    }

                    break;
                case "source":
                    yield return (element, "src");
                    break;
            }
        }
    }

    public static IReadOnlyList<Asset> Collect(IElement content, Func<Asset, string?>? rewrite)
    {
        var assets = new List<Asset>();
        var seen = new HashSet<(AssetKind, string)>();

        foreach (var (element, attribute) in Sources(content))
        {
            var url = element.GetAttribute(attribute)?.Trim();
            if (string.IsNullOrEmpty(url) || url!.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var kind = Kind(element, attribute);
            var alt = element.LocalName == "img" ? element.GetAttribute("alt") : null;
            var asset = new Asset(kind, url, string.IsNullOrWhiteSpace(alt) ? null : alt);

            if (seen.Add((kind, url)))
            {
                assets.Add(asset);
            }

            if (rewrite?.Invoke(asset) is { } rewritten)
            {
                element.SetAttribute(attribute, rewritten);
                // A srcset would still point the browser (and the cleaned HTML) at the originals.
                element.RemoveAttribute("srcset");
            }
        }

        return assets;
    }

    private static AssetKind Kind(IElement element, string attribute)
    {
        if (attribute == "poster" || element.LocalName == "img")
        {
            return AssetKind.Image;
        }

        var media = element.LocalName == "source" ? element.ParentElement?.LocalName : element.LocalName;
        return media == "audio" ? AssetKind.Audio : AssetKind.Video;
    }
}
