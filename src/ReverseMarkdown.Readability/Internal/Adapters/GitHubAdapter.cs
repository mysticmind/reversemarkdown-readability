using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace ReverseMarkdown.Readability.Internal.Adapters;

// GitHub issues and pull requests. Generic scoring keeps the page chrome around a thread, or drops
// the short comments as clutter. This adapter reads the thread as posts: the first is the
// description, the rest follow under a "Comments" heading, each quoted under its author and date
// (the layout Defuddle's GitHub extractor uses). Both the classic markup (pull requests, older
// issue pages) and the React issue viewer are handled.
internal sealed class GitHubAdapter : SiteAdapter
{
    private static readonly Regex ThreadPath = new(
        @"^/[^/]+/[^/]+/(issues|pull)/\d+(/|$)", RegexOptions.CultureInvariant);

    public override string Name => "github";

    public override SiteContent? Extract(SiteAdapterContext context)
    {
        if (context.Url is not { } url ||
            !(url.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
              url.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase)) ||
            !ThreadPath.IsMatch(url.AbsolutePath))
        {
            return null;
        }

        var document = context.Document;
        var posts = ReactPosts(document);
        if (posts.Count == 0)
        {
            posts = ClassicPosts(document);
        }

        if (posts.Count == 0)
        {
            return null;
        }

        var content = document.CreateElement("div");
        MoveChildren(posts[0].Body, content);

        if (posts.Count > 1)
        {
            content.AppendChild(document.CreateElement("hr"));
            var heading = document.CreateElement("h2");
            heading.TextContent = "Comments";
            content.AppendChild(heading);

            foreach (var post in posts.Skip(1))
            {
                var quote = document.CreateElement("blockquote");
                var byline = document.CreateElement("p");
                var author = document.CreateElement("strong");
                author.TextContent = post.Author ?? "unknown";
                byline.AppendChild(author);
                if (Date(post.Time) is { } date)
                {
                    byline.AppendChild(document.CreateTextNode(" · " + date));
                }

                quote.AppendChild(byline);
                MoveChildren(post.Body, quote);
                content.AppendChild(quote);
            }
        }

        return new SiteContent(content)
        {
            Author = posts[0].Author,
            Published = posts[0].Time,
            SiteName = "GitHub",
        };
    }

    private sealed record Post(string? Author, string? Time, IElement Body);

    // The React issue viewer: the opening post, then one .react-issue-comment per comment.
    private static List<Post> ReactPosts(IDocument document)
    {
        var posts = new List<Post>();
        if (document.QuerySelector("[data-testid=issue-body]") is not { } issue ||
            issue.QuerySelector(".markdown-body") is not { } issueBody)
        {
            return posts;
        }

        posts.Add(new Post(
            Text(issue.QuerySelector("[data-testid=issue-body-header-author]")),
            issue.QuerySelector("relative-time[datetime]")?.GetAttribute("datetime"),
            issueBody));

        foreach (var comment in document.QuerySelectorAll(".react-issue-comment"))
        {
            if (comment.QuerySelector(".markdown-body") is { } body)
            {
                posts.Add(new Post(
                    Text(comment.QuerySelector("[data-testid=avatar-link]")),
                    comment.QuerySelector("relative-time[datetime]")?.GetAttribute("datetime"),
                    body));
            }
        }

        return posts;
    }

    // The classic markup: every .comment-body in page order, with the author and time from the
    // comment that holds it. The first is the issue or pull request description.
    private static List<Post> ClassicPosts(IDocument document)
    {
        var posts = new List<Post>();
        foreach (var body in document.QuerySelectorAll(".comment-body"))
        {
            if (body.ParentElement?.Closest(".comment-body") is not null)
            {
                continue;
            }

            var comment = body.Closest(".js-comment, .timeline-comment, .review-comment");
            posts.Add(new Post(
                Text(comment?.QuerySelector("a.author")),
                comment?.QuerySelector("relative-time[datetime]")?.GetAttribute("datetime"),
                body));
        }

        return posts;
    }

    private static string? Text(IElement? element)
    {
        var text = element?.TextContent.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static string? Date(string? time) =>
        DateTimeOffset.TryParse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
            ? date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : null;

    private static void MoveChildren(IElement from, IElement to)
    {
        while (from.FirstChild is { } child)
        {
            to.AppendChild(child);
        }
    }
}
