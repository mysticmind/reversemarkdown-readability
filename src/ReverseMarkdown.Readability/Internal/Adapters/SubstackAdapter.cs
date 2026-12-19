using System;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace ReverseMarkdown.Readability.Internal.Adapters;

// Substack posts and notes.
//
// Notes (substack.com/@user/note/c-123) are short social posts inside a feed: generic scoring either
// picks up the neighbouring notes or, on the app pages, very little at all. This adapter takes the
// note the URL names (the permalink unit when the page has one), its text and its image, and falls
// back to the note's schema.org SocialMediaPosting text when the page holds no rendered note.
//
// Posts (/p/slug) are recognised on substack.com subdomains and on custom domains, where the only
// sign is the page itself loading from substackcdn.com. Their body is .body.markup, without the
// share buttons, subscribe forms and "For more on this topic" embeds.
internal sealed class SubstackAdapter : SiteAdapter
{
    private static readonly Regex NotePath = new(
        @"^/(@[^/]+/)?note/c-\d+(/|$)", RegexOptions.CultureInvariant);

    private const string PostClutter =
        ".button-wrapper, [data-component-name=ButtonCreateButton], " +
        "[data-component-name=SubscribeWidgetToDOM], .subscription-widget-wrap, .subscription-widget, " +
        "[data-component-name=DigestPostEmbed], .captioned-button-wrap, .share-dialog";

    public override string Name => "substack";

    public override SiteContent? Extract(SiteAdapterContext context)
    {
        var url = context.Url;
        var document = context.Document;

        if (url is not null && IsSubstackHost(url) && NotePath.IsMatch(url.AbsolutePath))
        {
            return Note(document);
        }

        if (url is not null && url.AbsolutePath.StartsWith("/p/", StringComparison.Ordinal) &&
            (IsSubstackHost(url) || LoadsFromSubstack(document)))
        {
            return Post(document);
        }

        return null;
    }

    private static bool IsSubstackHost(Uri url) =>
        url.Host.Equals("substack.com", StringComparison.OrdinalIgnoreCase) ||
        url.Host.EndsWith(".substack.com", StringComparison.OrdinalIgnoreCase);

    // A custom domain names nothing of Substack in its URL; its pages load their scripts, styles and
    // images from substackcdn.com.
    private static bool LoadsFromSubstack(IDocument document) =>
        document.QuerySelector(
            "link[href*='//substackcdn.com'], script[src*='//substackcdn.com']") is not null;

    private static SiteContent? Note(IDocument document)
    {
        var unit = document.QuerySelector("[class*=feedPermalinkUnit-]");
        var body = (unit ?? (IParentNode)document).QuerySelector(
            "[class*=feedCommentBody-] .ProseMirror");

        var content = document.CreateElement("div");
        string? author = null;

        if (body is not null)
        {
            MoveChildren(body, content);
            unit ??= Card(body);
            author = unit?.QuerySelectorAll("a[href^='/@']")
                .Where(a => !(a.GetAttribute("href") ?? "").Contains("/note/"))
                .Select(a => a.TextContent.Trim())
                .FirstOrDefault(text => text.Length > 0);
            AddImages(document, unit, content);
        }

        var posting = Posting(document);
        if (content.ChildElementCount == 0 && posting?.Text is { } text)
        {
            foreach (var paragraph in Regex.Split(text, @"\n\s*\n"))
            {
                if (paragraph.Trim() is { Length: > 0 } trimmed)
                {
                    var p = document.CreateElement("p");
                    p.TextContent = trimmed;
                    content.AppendChild(p);
                }
            }
        }

        if (content.ChildElementCount == 0)
        {
            return null;
        }

        return new SiteContent(content)
        {
            Author = author ?? posting?.Author,
            Published = posting?.Published,
            SiteName = "Substack",
        };
    }

    // The note card around a note body: the nearest ancestor that also holds the author link.
    private static IElement? Card(IElement body)
    {
        for (var element = body.ParentElement; element is not null; element = element.ParentElement)
        {
            if (element.QuerySelector("a[href^='/@']") is not null)
            {
                return element;
            }
        }

        return null;
    }

    // The note's images sit beside its text. The grid shows thumbnails; when the note has a single
    // image, og:image is the same picture at full size.
    private static void AddImages(IDocument document, IElement? unit, IElement content)
    {
        var images = unit?.QuerySelector("[class*=imageGrid-]")?.QuerySelectorAll("img").ToList();
        if (images is not { Count: > 0 })
        {
            return;
        }

        var ogImage = document.QuerySelector("meta[property='og:image']")?.GetAttribute("content");
        if (images.Count == 1 && !string.IsNullOrWhiteSpace(ogImage))
        {
            var image = document.CreateElement("img");
            image.SetAttribute("src", ogImage);
            image.SetAttribute("alt", images[0].GetAttribute("alt") ?? "");
            content.AppendChild(image);
            return;
        }

        foreach (var image in images)
        {
            content.AppendChild(image);
        }
    }

    private sealed record SocialPosting(string? Text, string? Author, string? Published);

    private static SocialPosting? Posting(IDocument document)
    {
        foreach (var script in document.QuerySelectorAll("script[type='application/ld+json']"))
        {
            try
            {
                using var json = JsonDocument.Parse(script.TextContent);
                var root = json.RootElement;
                if (root.ValueKind == JsonValueKind.Object &&
                    String(root, "@type") == "SocialMediaPosting")
                {
                    var author = root.TryGetProperty("author", out var a) && a.ValueKind == JsonValueKind.Object
                        ? String(a, "name")
                        : null;
                    return new SocialPosting(
                        String(root, "text"), author, String(root, "dateCreated") ?? String(root, "datePublished"));
                }
            }
            catch (JsonException)
            {
                // Not valid JSON: try the next block.
            }
        }

        return null;
    }

    private static string? String(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static SiteContent? Post(IDocument document)
    {
        var body = document.QuerySelector(".available-content .body.markup") ??
                   document.QuerySelector("article .body.markup, .post .body.markup");
        if (body is null)
        {
            return null;
        }

        foreach (var embed in body.QuerySelectorAll("[data-component-name=DigestPostEmbed]").ToList())
        {
            // The embed's label ("For more on this topic") is a paragraph of its own just before it.
            if (embed.PreviousElementSibling is { LocalName: "p" } label &&
                label.TextContent.Trim() is { Length: > 0 and < 60 } text &&
                !".!?:".Contains(text[text.Length - 1]))
            {
                label.Remove();
            }
        }

        foreach (var element in body.QuerySelectorAll(PostClutter).ToList())
        {
            element.Remove();
        }

        RemoveDoubledRules(body);

        var content = document.CreateElement("div");
        MoveChildren(body, content);

        return new SiteContent(content)
        {
            Title = Text(document.QuerySelector("h1.post-title")),
            Description = Text(document.QuerySelector("h3.subtitle")),
        };
    }

    // Removing an embed can leave two rules with nothing between them; keep one.
    private static void RemoveDoubledRules(IElement body)
    {
        IElement? previous = null;
        foreach (var element in body.Children.ToList())
        {
            if (IsRule(element) && previous is not null && IsRule(previous))
            {
                element.Remove();
                continue;
            }

            previous = element;
        }
    }

    private static bool IsRule(IElement element) =>
        element.LocalName == "hr" ||
        (element.LocalName == "div" && element.ChildElementCount == 1 && element.FirstElementChild!.LocalName == "hr" &&
         element.TextContent.Trim().Length == 0);

    private static string? Text(IElement? element)
    {
        var text = element?.TextContent.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static void MoveChildren(IElement from, IElement to)
    {
        while (from.FirstChild is { } child)
        {
            to.AppendChild(child);
        }
    }
}
